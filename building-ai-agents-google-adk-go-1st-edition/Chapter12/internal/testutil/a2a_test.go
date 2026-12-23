package testutil

import (
	"context"
	"errors"
	"strings"
	"testing"

	"incidentops/internal/a2a"
	"incidentops/internal/controller"
	"incidentops/internal/domain"
	"incidentops/internal/workflow"
)

// TestA2AHandoffContracts validates request construction and response handling
// in the controller from Chapter 9.
func TestA2AHandoffContracts(t *testing.T) {
	client := NewMockA2AClient()
	ctrl := controller.NewIncidentWorkflowController(
		workflow.NewInMemoryWorkflowStore(), client, workflow.NewPluginChain())

	// Each diagnostic step asks with the ID <capability>-<incident ID>.
	diagnose := func(ctx context.Context, incidentID string) (*a2a.DiagnosticSnapshot, error) {
		return ctrl.RunDiagnosticsParallel(ctx, domain.Incident{ID: incidentID}, domain.Alert{})
	}

	t.Run("timeout_budget_propagation", func(t *testing.T) {
		ctx, cancel := context.WithTimeout(context.Background(), 0)
		defer cancel()

		_, err := diagnose(ctx, "test-1")
		if !errors.Is(err, context.DeadlineExceeded) {
			t.Errorf("expected deadline exceeded, got %v", err)
		}
	})

	t.Run("rejected_handoff", func(t *testing.T) {
		client.SetHandoffResponse("task-fetch_logs-req-123", &a2a.HandoffResponse{
			RequestID: "fetch_logs-req-123",
			Accepted:  false,
			State:     a2a.TaskStateFailed,
			Message:   "Agent unavailable",
		})

		_, err := diagnose(context.Background(), "req-123")
		if err == nil || !strings.Contains(err.Error(), "Agent unavailable") {
			t.Errorf("expected rejected handoff, got %v", err)
		}
	})

	t.Run("artifact_return", func(t *testing.T) {
		client.SetHandoffResponse("task-fetch_logs-diag-456", &a2a.HandoffResponse{
			RequestID: "fetch_logs-diag-456",
			Accepted:  true,
			State:     a2a.TaskStateCompleted,
			Artifacts: []a2a.Artifact{{
				ID:    "snap-1",
				Parts: []a2a.Part{{Type: a2a.PartTypeJSON, Data: []byte(`{"logs":[{"message":"pool exhausted"}]}`)}},
			}},
		})

		snapshot, err := diagnose(context.Background(), "diag-456")
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}

		if len(snapshot.Logs) != 1 {
			t.Errorf("expected 1 log entry, got %d", len(snapshot.Logs))
		}
	})
}
