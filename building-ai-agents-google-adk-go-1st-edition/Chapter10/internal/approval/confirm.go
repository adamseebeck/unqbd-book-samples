package approval

import (
	"context"
	"crypto/rand"
	"database/sql"
	"errors"
	"fmt"
	"time"

	"go.opentelemetry.io/otel"
	"go.opentelemetry.io/otel/attribute"
	"go.opentelemetry.io/otel/trace"
	"incidentops/internal/domain"
)

// RequireConfirmation checks for existing approval or creates a new pending request.
// Returns nil if approved, ErrApprovalPending if waiting, or error if denied/expired.
func RequireConfirmation(
	ctx context.Context,
	store ApprovalStore,
	actionType domain.ActionType,
	workflowID string,
	stepName string,
	incidentID string,
	serviceName string,
	rationale string,
	timeout time.Duration,
) (string, error) {
	ctx, span := otel.Tracer("incidentops").Start(ctx, "RequireConfirmation")
	defer span.End()

	// Check for existing approval
	existing, err := store.GetByStep(ctx, workflowID, stepName)
	if err == nil {
		span.AddEvent("approval_found", trace.WithAttributes(
			attribute.String("approval.status", string(existing.Status)),
		))
		return existing.ID, checkApproval(existing, actionType, workflowID, stepName, incidentID, serviceName)
	}
	if !errors.Is(err, sql.ErrNoRows) {
		span.RecordError(err)
		return "", fmt.Errorf("checking existing approval: %w", err)
	}

	// Create new pending approval
	spanContext := span.SpanContext()
	now := time.Now().UTC()
	req := domain.ApprovalRequest{
		ID:          "apr-" + rand.Text(),
		WorkflowID:  workflowID,
		StepName:    stepName,
		ActionType:  actionType,
		Status:      domain.ApprovalStatusPending,
		RequestedBy: "agent",
		Rationale:   rationale,
		TraceID:     spanContext.TraceID().String(),
		SpanID:      spanContext.SpanID().String(),
		CreatedAt:   now,
		ExpiresAt:   now.Add(timeout),
		IncidentID:  incidentID,
		ServiceName: serviceName,
	}

	if err := store.Create(ctx, req); err != nil {
		span.RecordError(err)
		return "", fmt.Errorf("persisting approval request: %w", err)
	}

	span.AddEvent("approval_created", trace.WithAttributes(
		attribute.String("approval.id", req.ID),
	))
	return req.ID, ErrApprovalPending
}

// checkApproval returns nil only for an approved request that is still valid
// and was made for exactly this workflow, step, action, incident, and service.
func checkApproval(req domain.ApprovalRequest, actionType domain.ActionType, workflowID, stepName, incidentID, serviceName string) error {
	if req.Status == domain.ApprovalStatusDenied {
		return fmt.Errorf("%w by %s: %s", ErrApprovalDenied, req.ApprovedBy, req.Rationale)
	}
	if req.Status == domain.ApprovalStatusExpired || time.Now().After(req.ExpiresAt) {
		return fmt.Errorf("request %s: %w", req.ID, ErrApprovalExpired)
	}
	if req.WorkflowID != workflowID || req.StepName != stepName || req.ActionType != actionType ||
		req.IncidentID != incidentID || req.ServiceName != serviceName {
		return fmt.Errorf("request %s was made for %s on %s, not %s on %s",
			req.ID, req.ActionType, req.ServiceName, actionType, serviceName)
	}
	switch req.Status {
	case domain.ApprovalStatusApproved:
		return nil
	case domain.ApprovalStatusPending:
		return ErrApprovalPending
	default:
		return fmt.Errorf("request %s has unknown status %q", req.ID, req.Status)
	}
}
