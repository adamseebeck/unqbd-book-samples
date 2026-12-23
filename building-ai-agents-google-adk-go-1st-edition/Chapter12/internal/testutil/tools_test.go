package testutil

import (
	"testing"

	"incidentops/internal/tools"
)

// TestToolRegistryValidation verifies tool registration and lookup.
func TestToolRegistryValidation(t *testing.T) {
	registry := tools.NewRegistry()

	mockTool := NewMockTool("fetch_alert_history", "Fetch historical alerts",
		map[string]interface{}{"type": "object"},
		tools.AlertHistoryResult{Count: 5}, nil)

	if err := registry.Register(mockTool); err != nil {
		t.Fatalf("failed to register tool: %v", err)
	}

	// Test duplicate registration
	if err := registry.Register(mockTool); err == nil {
		t.Error("expected error for duplicate registration, got nil")
	}

	retrieved, ok := registry.Get("fetch_alert_history")
	if !ok {
		t.Fatal("expected to find registered tool")
	}

	if retrieved.Name() != "fetch_alert_history" {
		t.Errorf("expected name fetch_alert_history, got %s", retrieved.Name())
	}
}
