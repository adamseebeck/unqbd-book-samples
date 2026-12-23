package domain

import (
	"time"
)

// ApprovalStatus represents the lifecycle state of a human confirmation request.
type ApprovalStatus string

const (
	ApprovalStatusPending  ApprovalStatus = "pending"
	ApprovalStatusApproved ApprovalStatus = "approved"
	ApprovalStatusDenied   ApprovalStatus = "denied"
	ApprovalStatusExpired  ApprovalStatus = "expired"
)

// ActionType categorizes sensitive operations requiring human oversight.
type ActionType string

const (
	ActionTypeRollback          ActionType = "rollback"
	ActionTypePage              ActionType = "page"
	ActionTypeCustomerUpdate    ActionType = "customer_update"
	ActionTypeDatabaseMigration ActionType = "database_migration"
)

// ApprovalRequest captures the context and state of a pending human decision.
type ApprovalRequest struct {
	ID          string         `json:"id"`
	WorkflowID  string         `json:"workflow_id"`
	StepName    string         `json:"step_name"`
	ActionType  ActionType     `json:"action_type"`
	Status      ApprovalStatus `json:"status"`
	RequestedBy string         `json:"requested_by"`
	ApprovedBy  string         `json:"approved_by,omitempty"`
	Rationale   string         `json:"rationale,omitempty"`
	TraceID     string         `json:"trace_id"`
	SpanID      string         `json:"span_id"`
	CreatedAt   time.Time      `json:"created_at"`
	ExpiresAt   time.Time      `json:"expires_at"`
	ResolvedAt  *time.Time     `json:"resolved_at,omitempty"`
	IncidentID  string         `json:"incident_id"`
	ServiceName string         `json:"service_name"`
}

// AuditEvent records agent decisions and human approvals for compliance.
type AuditEvent struct {
	ID        string            `json:"id"`
	Timestamp time.Time         `json:"timestamp"`
	Type      string            `json:"type"`
	Actor     string            `json:"actor"`
	Action    string            `json:"action"`
	Resource  string            `json:"resource"`
	Outcome   string            `json:"outcome"`
	Rationale string            `json:"rationale"`
	TraceID   string            `json:"trace_id"`
	Metadata  map[string]string `json:"metadata"`
}
