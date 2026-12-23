package workflow

import (
	"context"
	"database/sql"
	"encoding/json"
	"fmt"
)

// PostgresWorkflowStore keeps paused workflows across process restarts.
type PostgresWorkflowStore struct {
	db *sql.DB
}

func NewPostgresWorkflowStore(db *sql.DB) *PostgresWorkflowStore {
	return &PostgresWorkflowStore{db: db}
}

func (s *PostgresWorkflowStore) Save(ctx context.Context, state WorkflowState) error {
	data, err := json.Marshal(state)
	if err != nil {
		return fmt.Errorf("marshaling workflow state: %w", err)
	}
	_, err = s.db.ExecContext(ctx,
		`INSERT INTO workflow_states (id, state, updated_at) VALUES ($1, $2, CURRENT_TIMESTAMP)
         ON CONFLICT (id) DO UPDATE SET state = excluded.state, updated_at = excluded.updated_at`,
		state.ID, string(data))
	if err != nil {
		return fmt.Errorf("saving workflow state: %w", err)
	}
	return nil
}

func (s *PostgresWorkflowStore) Load(ctx context.Context, id string) (WorkflowState, error) {
	var data string
	if err := s.db.QueryRowContext(ctx, `SELECT state FROM workflow_states WHERE id = $1`, id).Scan(&data); err != nil {
		return WorkflowState{}, fmt.Errorf("loading workflow state %s: %w", id, err)
	}
	var state WorkflowState
	if err := json.Unmarshal([]byte(data), &state); err != nil {
		return WorkflowState{}, fmt.Errorf("parsing workflow state %s: %w", id, err)
	}
	return state, nil
}
