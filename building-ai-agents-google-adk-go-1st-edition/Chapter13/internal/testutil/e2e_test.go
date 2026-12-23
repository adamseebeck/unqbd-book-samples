package testutil

import (
	"context"
	"testing"

	"incidentops/internal/a2a"
	"incidentops/internal/controller"
	"incidentops/internal/workflow"
)

// TestEndToEndTriageWorkflow validates the complete incident flow.
func TestEndToEndTriageWorkflow(t *testing.T) {
	harness := NewWorkflowTestHarness()
	incident, alert := SetupTestIncident()

	harness.A2AClient.SetHandoffResponse("task-fetch_metrics-inc-123", &a2a.HandoffResponse{
		Accepted: true,
		Artifacts: []a2a.Artifact{{
			ID: "diag-snap",
			Parts: []a2a.Part{{
				Type: a2a.PartTypeJSON,
				Data: []byte(`{"service_name":"payment-api","metrics":{"cpu":85}}`),
			}},
		}},
	})

	ctrl := controller.NewIncidentWorkflowController(
		harness.WorkflowStore,
		harness.A2AClient,
		workflow.NewPluginChain(),
	)

	ctx := context.Background()

	if err := ctrl.RunTriageSequence(ctx, incident, alert); err != nil {
		t.Fatalf("triage failed: %v", err)
	}

	// Verify the stored state, not only the returned error
	state, found := harness.WorkflowStore.GetState("wf-" + incident.ID)
	if !found {
		t.Fatal("workflow state not found for incident")
	}

	if state.Status != workflow.StepStatusCompleted {
		t.Errorf("expected completed status, got %v", state.Status)
	}

	// Collect diagnostics through the mocked A2A client
	snapshot, err := ctrl.RunDiagnosticsParallel(ctx, incident, alert)
	if err != nil {
		t.Fatalf("diagnostics failed: %v", err)
	}
	if snapshot.Metrics["cpu"] != 85 {
		t.Errorf("expected cpu metric 85, got %v", snapshot.Metrics)
	}
}
