package approval

import (
	"cmp"
	"context"
	"crypto/rand"
	"database/sql"
	"encoding/json"
	"fmt"
	"time"

	"incidentops/internal/domain"
)

// Execer is a *sql.DB or, to write inside a transaction, a *sql.Tx.
type Execer interface {
	ExecContext(ctx context.Context, query string, args ...any) (sql.Result, error)
}

// SAIFAuditLogger writes audit events to PostgreSQL for compliance reporting.
type SAIFAuditLogger struct {
	db Execer
}

func NewSAIFAuditLogger(db Execer) *SAIFAuditLogger {
	return &SAIFAuditLogger{db: db}
}

func (l *SAIFAuditLogger) LogDecision(ctx context.Context, event domain.AuditEvent) error {
	metadata, err := json.Marshal(event.Metadata)
	if err != nil {
		return fmt.Errorf("marshaling metadata: %w", err)
	}

	_, err = l.db.ExecContext(ctx,
		`INSERT INTO audit_events (id, timestamp, type, actor, action, resource, outcome, rationale, trace_id, metadata)
         VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10)`,
		cmp.Or(event.ID, "aud-"+rand.Text()), event.Timestamp, event.Type, event.Actor, event.Action,
		event.Resource, event.Outcome, event.Rationale, event.TraceID, string(metadata))
	if err != nil {
		return fmt.Errorf("inserting audit event: %w", err)
	}
	return nil
}

func (l *SAIFAuditLogger) LogApproval(ctx context.Context, req domain.ApprovalRequest, action string) error {
	return l.LogDecision(ctx, domain.AuditEvent{
		Timestamp: time.Now().UTC(),
		Type:      "approval",
		Actor:     cmp.Or(req.ApprovedBy, req.RequestedBy),
		Action:    action,
		Resource:  string(req.ActionType),
		Outcome:   string(req.Status),
		Rationale: req.Rationale,
		TraceID:   req.TraceID,
		Metadata: map[string]string{
			"approval_id": req.ID,
			"workflow_id": req.WorkflowID,
			"incident_id": req.IncidentID,
		},
	})
}
