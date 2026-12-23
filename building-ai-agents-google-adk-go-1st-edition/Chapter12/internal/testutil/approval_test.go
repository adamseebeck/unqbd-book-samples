package testutil

import (
	"context"
	"errors"
	"testing"
	"time"

	"incidentops/internal/approval"
	"incidentops/internal/domain"
)

// requireRollback asks the approval gate from Chapter 10 whether step may run.
func requireRollback(ctx context.Context, store approval.ApprovalStore, workflowID, step string) error {
	_, err := approval.RequireConfirmation(ctx, store, domain.ActionTypeRollback,
		workflowID, step, "inc-123", "payment-api", "rollback needed", 30*time.Minute)
	return err
}

// TestApprovalLifecycle verifies state transitions and expiration.
func TestApprovalLifecycle(t *testing.T) {
	store := NewMockApprovalStore()
	ctx := context.Background()

	t.Run("pending_to_approved", func(t *testing.T) {
		// Asking creates the request; asking again must not open the gate.
		for range 2 {
			if err := requireRollback(ctx, store, "wf-1", "rollback"); !errors.Is(err, approval.ErrApprovalPending) {
				t.Fatalf("expected pending, got %v", err)
			}
		}
		req, err := store.GetByWorkflow(ctx, "wf-1")
		if err != nil {
			t.Fatalf("lookup failed: %v", err)
		}

		handler := approval.NewStoreConfirmationHandler(store)
		if _, err := handler.Resolve(ctx, req.ID, true, "operator-1", "looks right"); err != nil {
			t.Fatal(err)
		}

		if err := requireRollback(ctx, store, "wf-1", "rollback"); err != nil {
			t.Errorf("approved step refused: %v", err)
		}
		// One approval opens one step only.
		if err := requireRollback(ctx, store, "wf-1", "second_rollback"); !errors.Is(err, approval.ErrApprovalPending) {
			t.Errorf("expected pending for another step, got %v", err)
		}
		// A decision is final.
		if _, err := handler.Resolve(ctx, req.ID, false, "operator-2", "too late"); !errors.Is(err, approval.ErrAlreadyResolved) {
			t.Errorf("expected already resolved, got %v", err)
		}
	})

	t.Run("expiration_detection", func(t *testing.T) {
		// The gate compares ExpiresAt with the real time, so this clock starts
		// 31 minutes ago: an approval made then for 30 minutes is over.
		clock := NewMockClock(time.Now().Add(-31 * time.Minute))
		approve := func(step string) {
			err := store.Create(ctx, domain.ApprovalRequest{
				ID:          "app-" + step,
				WorkflowID:  "wf-2",
				StepName:    step,
				ActionType:  domain.ActionTypeRollback,
				IncidentID:  "inc-123",
				ServiceName: "payment-api",
				Status:      domain.ApprovalStatusApproved,
				CreatedAt:   clock.Now(),
				ExpiresAt:   clock.Now().Add(30 * time.Minute),
			})
			if err != nil {
				t.Fatal(err)
			}
		}

		approve("old_step")
		if err := requireRollback(ctx, store, "wf-2", "old_step"); !errors.Is(err, approval.ErrApprovalExpired) {
			t.Errorf("expected expired, got %v", err)
		}

		// Two minutes later on the mock clock, the approval is still valid now.
		clock.Advance(2 * time.Minute)
		approve("new_step")
		if err := requireRollback(ctx, store, "wf-2", "new_step"); err != nil {
			t.Errorf("valid approval refused: %v", err)
		}
	})
}
