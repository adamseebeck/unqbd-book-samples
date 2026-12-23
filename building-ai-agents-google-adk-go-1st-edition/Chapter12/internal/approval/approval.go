package approval

import (
	"context"
	"errors"

	"incidentops/internal/domain"
)

var (
	// ErrApprovalPending indicates the workflow must pause awaiting human input.
	ErrApprovalPending = errors.New("approval pending")
	// ErrApprovalDenied indicates that an operator refused the action.
	ErrApprovalDenied = errors.New("approval denied")
	// ErrApprovalExpired indicates that ExpiresAt has passed.
	ErrApprovalExpired = errors.New("approval expired")
	// ErrAlreadyResolved indicates a second decision for a closed request.
	ErrAlreadyResolved = errors.New("approval already resolved")
)

// ApprovalStore persists approval requests and their states.
type ApprovalStore interface {
	Create(ctx context.Context, req domain.ApprovalRequest) error
	// Update closes a pending request, or returns ErrAlreadyResolved.
	Update(ctx context.Context, req domain.ApprovalRequest) error
	GetByID(ctx context.Context, id string) (domain.ApprovalRequest, error)
	// GetByWorkflow returns the pending request of a workflow.
	GetByWorkflow(ctx context.Context, workflowID string) (domain.ApprovalRequest, error)
	// GetByStep returns the request for one step, whatever its status.
	GetByStep(ctx context.Context, workflowID string, stepName string) (domain.ApprovalRequest, error)
	ListPending(ctx context.Context) ([]domain.ApprovalRequest, error)
}

// ConfirmationHandler applies an operator's decision to a pending approval.
type ConfirmationHandler interface {
	Resolve(ctx context.Context, approvalID string, approved bool, actor string, rationale string) (*domain.ApprovalRequest, error)
}

// AuditLogger writes structured audit events for compliance.
type AuditLogger interface {
	LogDecision(ctx context.Context, event domain.AuditEvent) error
	LogApproval(ctx context.Context, req domain.ApprovalRequest, action string) error
}
