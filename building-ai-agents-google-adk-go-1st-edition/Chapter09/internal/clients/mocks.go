package clients

import (
	"context"

	"incidentops/internal/tools"
)

// Mock implementations for testing.
type MockAlertHistoryClient struct {
	Response *tools.AlertHistoryResult
	Err      error
}

func (m *MockAlertHistoryClient) Query(ctx context.Context, req tools.AlertHistoryQuery) (*tools.AlertHistoryResult, error) {
	return m.Response, m.Err
}

type MockRunbookClient struct {
	Response *tools.Runbook
	Err      error
}

func (m *MockRunbookClient) Get(ctx context.Context, req tools.RunbookQuery) (*tools.Runbook, error) {
	return m.Response, m.Err
}

type MockServiceHealthClient struct {
	Response *tools.ServiceHealthResult
	Err      error
}

func (m *MockServiceHealthClient) Check(ctx context.Context, req tools.ServiceHealthQuery) (*tools.ServiceHealthResult, error) {
	return m.Response, m.Err
}
