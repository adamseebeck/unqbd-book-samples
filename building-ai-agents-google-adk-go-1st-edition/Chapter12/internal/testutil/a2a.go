package testutil

import (
	"context"
	"sync"

	"incidentops/internal/a2a"
)

// MockA2AClient implements A2AClient for testing without network.
type MockA2AClient struct {
	mu       sync.Mutex
	Handoffs map[string]*a2a.HandoffResponse
	Messages map[string]*a2a.A2AMessage
	Err      error
}

// NewMockA2AClient creates a mock client with empty response maps.
func NewMockA2AClient() *MockA2AClient {
	return &MockA2AClient{
		Handoffs: make(map[string]*a2a.HandoffResponse),
		Messages: make(map[string]*a2a.A2AMessage),
	}
}

func (m *MockA2AClient) Send(ctx context.Context, msg a2a.A2AMessage) (*a2a.A2AMessage, error) {
	if err := ctx.Err(); err != nil {
		return nil, err
	}

	m.mu.Lock()
	defer m.mu.Unlock()
	if m.Err != nil {
		return nil, m.Err
	}
	m.Messages[msg.ID] = &msg
	return &a2a.A2AMessage{ID: msg.ID, Task: msg.Task}, nil
}

func (m *MockA2AClient) Handoff(ctx context.Context, req a2a.HandoffRequest) (*a2a.HandoffResponse, error) {
	if err := ctx.Err(); err != nil {
		return nil, err
	}

	m.mu.Lock()
	defer m.mu.Unlock()
	if m.Err != nil {
		return nil, m.Err
	}
	if resp, ok := m.Handoffs[req.Task.ID]; ok {
		return resp, nil
	}
	return &a2a.HandoffResponse{
		RequestID: req.RequestID,
		Accepted:  true,
		TaskID:    "task-" + req.RequestID,
		State:     a2a.TaskStateWorking,
	}, nil
}

// SetHandoffResponse configures a specific response for a task ID.
func (m *MockA2AClient) SetHandoffResponse(taskID string, resp *a2a.HandoffResponse) {
	m.mu.Lock()
	defer m.mu.Unlock()
	m.Handoffs[taskID] = resp
}
