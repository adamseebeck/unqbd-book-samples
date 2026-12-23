// cmd/workflowdemo/main.go
// Runs the three workflows of Chapter 9 against the diagnostics agent of Chapter 8.
package main

import (
	"context"
	"crypto/rand"
	"fmt"
	"log"
	"net/http/httptest"
	"time"

	"incidentops/internal/a2a"
	"incidentops/internal/controller"
	"incidentops/internal/domain"
	"incidentops/internal/workflow"
)

func main() {
	ctx := context.Background()
	token := rand.Text() // client and agent share one process, so they share one secret

	// 1. Serve the diagnostics agent and register its address.
	directory := a2a.NewInMemoryAgentDirectory()
	propagator := a2a.NewDefaultSessionPropagator()
	diagnostics := a2a.NewDiagnosticsAgent("diagnostics-agent", directory, propagator)
	srv := httptest.NewServer(a2a.NewA2AServer(diagnostics, propagator, token).Handler())
	defer srv.Close()

	card := diagnostics.GetAgentCard()
	card.Endpoint = srv.URL
	if err := directory.Register(ctx, card); err != nil {
		log.Fatal(err)
	}

	// 2. Retries on the outside, circuit breaker on the inside.
	store := workflow.NewInMemoryWorkflowStore()
	client := a2a.NewHTTPA2AClient(directory, 5*time.Second, a2a.RetryPolicy{MaxAttempts: 1}, nil, token)
	plugins := workflow.NewPluginChain(
		workflow.NewRetryRecoveryPlugin(100*time.Millisecond, 2*time.Second),
		workflow.NewCircuitBreakerRecoveryPlugin(5, time.Minute),
	)
	ctrl := controller.NewIncidentWorkflowController(store, client, plugins)

	incident := domain.Incident{ID: "INC-42", Title: "Checkout 5xx spike", AffectedService: "checkout-api", Severity: domain.SeverityHigh}
	alert := domain.Alert{ID: "alert-001", Fingerprint: "checkout-5xx", ServiceName: "checkout-api", Severity: domain.SeverityHigh}

	// 3. Run the three patterns.
	if err := ctrl.RunTriageSequence(ctx, incident, alert); err != nil {
		log.Fatal(err)
	}
	snapshot, err := ctrl.RunDiagnosticsParallel(ctx, incident, alert)
	if err != nil {
		log.Printf("some diagnostics are missing: %v", err)
	}
	fmt.Printf("diagnostics: %d log line(s), metrics %v, version %s\n", len(snapshot.Logs), snapshot.Metrics, snapshot.DeployState.Version)
	if err := ctrl.RunRefinementLoop(ctx, incident, alert, 10); err != nil {
		log.Fatal(err)
	}

	// 4. Every workflow left a record that can be loaded and resumed.
	for _, id := range []string{"wf-INC-42", "diag-wf-INC-42", "refine-wf-INC-42"} {
		state, err := store.Load(ctx, id)
		if err != nil {
			log.Fatal(err)
		}
		fmt.Printf("%s: %s, %d steps, termination %q\n", id, state.Status, len(state.StepResults), state.TerminationReason)
	}
}
