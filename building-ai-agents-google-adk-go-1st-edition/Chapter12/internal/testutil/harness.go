package testutil

import (
	"time"

	"incidentops/internal/domain"
	"incidentops/internal/tools"
)

// WorkflowTestHarness composes mocks for end-to-end testing.
type WorkflowTestHarness struct {
	ApprovalStore *MockApprovalStore
	WorkflowStore *MockWorkflowStore
	A2AClient     *MockA2AClient
	Clock         *MockClock
	Registry      *tools.Registry
}

// NewWorkflowTestHarness creates a fully initialized test harness.
func NewWorkflowTestHarness() *WorkflowTestHarness {
	return &WorkflowTestHarness{
		ApprovalStore: NewMockApprovalStore(),
		WorkflowStore: NewMockWorkflowStore(),
		A2AClient:     NewMockA2AClient(),
		Clock:         NewMockClock(time.Now()), // the approval gate reads the real time
		Registry:      tools.NewRegistry(),
	}
}

// SetupTestIncident creates a standard incident and alert for tests.
func SetupTestIncident() (domain.Incident, domain.Alert) {
	incident := domain.Incident{
		ID:              "inc-123",
		Severity:        domain.SeverityHigh,
		Status:          domain.StatusOpen,
		AffectedService: "payment-api",
		Title:           "Payment processing latency",
		CreatedAt:       time.Now(),
		Owner:           "oncall-eng",
	}

	alert := domain.Alert{
		ID:          "alt-456",
		Source:      "prometheus",
		Fingerprint: "payment-latency-xyz",
		Summary:     "p99 latency > 2s",
		Severity:    domain.SeverityHigh,
		ServiceName: "payment-api",
	}

	return incident, alert
}
