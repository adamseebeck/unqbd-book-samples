package testutil

import (
	"context"
	"database/sql"
	"fmt"
	"sync"

	"incidentops/internal/approval"
	"incidentops/internal/domain"
)

// MockApprovalStore implements ApprovalStore for testing.
type MockApprovalStore struct {
	mu       sync.Mutex
	requests map[string]domain.ApprovalRequest
}

// NewMockApprovalStore creates an empty approval store.
func NewMockApprovalStore() *MockApprovalStore {
	return &MockApprovalStore{
		requests: make(map[string]domain.ApprovalRequest),
	}
}

func (m *MockApprovalStore) Create(ctx context.Context, req domain.ApprovalRequest) error {
	if err := ctx.Err(); err != nil {
		return err
	}

	m.mu.Lock()
	defer m.mu.Unlock()
	m.requests[req.ID] = req
	return nil
}

func (m *MockApprovalStore) Update(ctx context.Context, req domain.ApprovalRequest) error {
	if err := ctx.Err(); err != nil {
		return err
	}

	m.mu.Lock()
	defer m.mu.Unlock()
	if m.requests[req.ID].Status != domain.ApprovalStatusPending {
		return approval.ErrAlreadyResolved
	}
	m.requests[req.ID] = req
	return nil
}

func (m *MockApprovalStore) GetByID(ctx context.Context, id string) (domain.ApprovalRequest, error) {
	return m.first(ctx, func(r domain.ApprovalRequest) bool { return r.ID == id })
}

func (m *MockApprovalStore) GetByWorkflow(ctx context.Context, workflowID string) (domain.ApprovalRequest, error) {
	return m.first(ctx, func(r domain.ApprovalRequest) bool {
		return r.WorkflowID == workflowID && r.Status == domain.ApprovalStatusPending
	})
}

func (m *MockApprovalStore) GetByStep(ctx context.Context, workflowID, stepName string) (domain.ApprovalRequest, error) {
	return m.first(ctx, func(r domain.ApprovalRequest) bool {
		return r.WorkflowID == workflowID && r.StepName == stepName
	})
}

func (m *MockApprovalStore) ListPending(ctx context.Context) ([]domain.ApprovalRequest, error) {
	return m.find(ctx, func(r domain.ApprovalRequest) bool { return r.Status == domain.ApprovalStatusPending })
}

// find returns all requests that match accepts.
func (m *MockApprovalStore) find(ctx context.Context, match func(domain.ApprovalRequest) bool) ([]domain.ApprovalRequest, error) {
	if err := ctx.Err(); err != nil {
		return nil, err
	}

	m.mu.Lock()
	defer m.mu.Unlock()
	var found []domain.ApprovalRequest
	for _, r := range m.requests {
		if match(r) {
			found = append(found, r)
		}
	}
	return found, nil
}

func (m *MockApprovalStore) first(ctx context.Context, match func(domain.ApprovalRequest) bool) (domain.ApprovalRequest, error) {
	found, err := m.find(ctx, match)
	if err == nil && len(found) == 0 {
		err = fmt.Errorf("approval request: %w", sql.ErrNoRows)
	}
	if err != nil {
		return domain.ApprovalRequest{}, err
	}
	return found[0], nil
}
