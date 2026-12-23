package testutil

import (
	"context"
	"encoding/json"
	"sync"
)

// MockTool implements the Tool interface for testing.
type MockTool struct {
	name        string
	description string
	parameters  map[string]interface{}
	response    interface{}
	err         error
	mu          sync.Mutex
	CallCount   int
	LastParams  json.RawMessage
}

// NewMockTool creates a mock tool with canned responses.
func NewMockTool(name, description string, params map[string]interface{}, resp interface{}, err error) *MockTool {
	return &MockTool{
		name:        name,
		description: description,
		parameters:  params,
		response:    resp,
		err:         err,
	}
}

func (m *MockTool) Name() string                       { return m.name }
func (m *MockTool) Description() string                { return m.description }
func (m *MockTool) Parameters() map[string]interface{} { return m.parameters }

func (m *MockTool) Execute(ctx context.Context, params json.RawMessage) (interface{}, error) {
	m.mu.Lock()
	defer m.mu.Unlock()
	m.CallCount++
	m.LastParams = params
	return m.response, m.err
}
