package approval

import (
	"context"
	"database/sql"
	"fmt"
	"time"

	"incidentops/internal/domain"
)

const approvalColumns = `id, workflow_id, step_name, action_type, status, requested_by, approved_by,
    rationale, trace_id, span_id, created_at, expires_at, resolved_at, incident_id, service_name`

// PostgresApprovalStore keeps approval requests across process restarts.
type PostgresApprovalStore struct {
	db *sql.DB
}

func NewPostgresApprovalStore(db *sql.DB) *PostgresApprovalStore {
	return &PostgresApprovalStore{db: db}
}

func (s *PostgresApprovalStore) Create(ctx context.Context, req domain.ApprovalRequest) error {
	return s.change(ctx, req, "requested",
		`INSERT INTO approval_requests (`+approvalColumns+`)
         VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15)`,
		req.ID, req.WorkflowID, req.StepName, req.ActionType, req.Status, req.RequestedBy, req.ApprovedBy,
		req.Rationale, req.TraceID, req.SpanID, req.CreatedAt, req.ExpiresAt, req.ResolvedAt, req.IncidentID, req.ServiceName)
}

// Update changes a pending request only. When two operators decide at the same
// moment, the database lets one UPDATE through and the other changes no row.
func (s *PostgresApprovalStore) Update(ctx context.Context, req domain.ApprovalRequest) error {
	return s.change(ctx, req, "resolved",
		`UPDATE approval_requests SET status = $1, approved_by = $2, resolved_at = $3, rationale = $4
         WHERE id = $5 AND status = 'pending'`,
		req.Status, req.ApprovedBy, req.ResolvedAt, req.Rationale, req.ID)
}

// change writes the request and its audit event in one transaction. If the
// audit event cannot be written, the change is undone and no action follows.
func (s *PostgresApprovalStore) change(ctx context.Context, req domain.ApprovalRequest, action, query string, args ...any) error {
	tx, err := s.db.BeginTx(ctx, nil)
	if err != nil {
		return fmt.Errorf("starting transaction: %w", err)
	}
	defer tx.Rollback() // does nothing after a commit

	result, err := tx.ExecContext(ctx, query, args...)
	if err != nil {
		return fmt.Errorf("storing approval %s: %w", req.ID, err)
	}
	rows, err := result.RowsAffected()
	if err != nil {
		return fmt.Errorf("storing approval %s: %w", req.ID, err)
	}
	if rows == 0 {
		return ErrAlreadyResolved
	}
	if err := NewSAIFAuditLogger(tx).LogApproval(ctx, req, action); err != nil {
		return err
	}
	return tx.Commit()
}

func (s *PostgresApprovalStore) GetByID(ctx context.Context, id string) (domain.ApprovalRequest, error) {
	return scanApproval(s.db.QueryRowContext(ctx,
		`SELECT `+approvalColumns+` FROM approval_requests WHERE id = $1`, id))
}

func (s *PostgresApprovalStore) GetByWorkflow(ctx context.Context, workflowID string) (domain.ApprovalRequest, error) {
	return scanApproval(s.db.QueryRowContext(ctx,
		`SELECT `+approvalColumns+` FROM approval_requests WHERE workflow_id = $1 AND status = 'pending'`, workflowID))
}

func (s *PostgresApprovalStore) GetByStep(ctx context.Context, workflowID string, stepName string) (domain.ApprovalRequest, error) {
	return scanApproval(s.db.QueryRowContext(ctx,
		`SELECT `+approvalColumns+` FROM approval_requests WHERE workflow_id = $1 AND step_name = $2`, workflowID, stepName))
}

func (s *PostgresApprovalStore) ListPending(ctx context.Context) ([]domain.ApprovalRequest, error) {
	rows, err := s.db.QueryContext(ctx,
		`SELECT `+approvalColumns+` FROM approval_requests
         WHERE status = 'pending' AND expires_at > $1 ORDER BY created_at`, time.Now().UTC())
	if err != nil {
		return nil, fmt.Errorf("listing approvals: %w", err)
	}
	defer rows.Close()

	pending := []domain.ApprovalRequest{}
	for rows.Next() {
		req, err := scanApproval(rows)
		if err != nil {
			return nil, err
		}
		pending = append(pending, req)
	}
	return pending, rows.Err()
}

// scanApproval reads one row in the order of approvalColumns.
func scanApproval(row interface{ Scan(dest ...any) error }) (domain.ApprovalRequest, error) {
	var req domain.ApprovalRequest
	err := row.Scan(&req.ID, &req.WorkflowID, &req.StepName, &req.ActionType, &req.Status, &req.RequestedBy, &req.ApprovedBy,
		&req.Rationale, &req.TraceID, &req.SpanID, &req.CreatedAt, &req.ExpiresAt, &req.ResolvedAt, &req.IncidentID, &req.ServiceName)
	if err != nil {
		return req, fmt.Errorf("reading approval: %w", err)
	}
	return req, nil
}
