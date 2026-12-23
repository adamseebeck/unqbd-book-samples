package testutil

import (
	"context"
	"fmt"
	"maps"
	"sync"

	"incidentops/internal/workflow"
)

// MockWorkflowStore implements WorkflowStore for testing.
type MockWorkflowStore struct {
	mu     sync.Mutex
	states map[string]workflow.WorkflowState
	Saves  []workflow.WorkflowState
}

// NewMockWorkflowStore creates an empty mock store.
func NewMockWorkflowStore() *MockWorkflowStore {
	return &MockWorkflowStore{
		states: make(map[string]workflow.WorkflowState),
	}
}

func (m *MockWorkflowStore) Save(ctx context.Context, state workflow.WorkflowState) error {
	if err := ctx.Err(); err != nil {
		return err
	}

	m.mu.Lock()
	defer m.mu.Unlock()
	// Copy the maps: the running workflow keeps changing its own.
	state.StepResults = maps.Clone(state.StepResults)
	state.SessionData = maps.Clone(state.SessionData)
	m.states[state.ID] = state
	m.Saves = append(m.Saves, state)
	return nil
}

func (m *MockWorkflowStore) Load(ctx context.Context, id string) (workflow.WorkflowState, error) {
	if err := ctx.Err(); err != nil {
		return workflow.WorkflowState{}, err
	}

	m.mu.Lock()
	defer m.mu.Unlock()
	if s, ok := m.states[id]; ok {
		return s, nil
	}
	return workflow.WorkflowState{}, fmt.Errorf("workflow %s not found", id)
}

// GetState returns the current state for inspection.
func (m *MockWorkflowStore) GetState(id string) (workflow.WorkflowState, bool) {
	m.mu.Lock()
	defer m.mu.Unlock()
	s, ok := m.states[id]
	return s, ok
}
