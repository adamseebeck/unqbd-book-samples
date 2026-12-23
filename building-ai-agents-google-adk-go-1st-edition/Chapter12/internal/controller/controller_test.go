package controller

import (
	"context"
	"encoding/json"
	"errors"
	"net/http/httptest"
	"sync"
	"sync/atomic"
	"testing"
	"time"

	"incidentops/internal/a2a"
	"incidentops/internal/domain"
	"incidentops/internal/workflow"
)

var (
	testIncident = domain.Incident{ID: "INC-1", AffectedService: "checkout", Severity: domain.SeverityHigh}
	testAlert    = domain.Alert{ID: "alert-1", Fingerprint: "f-1"}
)

func retryPlugins() *workflow.PluginChain {
	return workflow.NewPluginChain(workflow.NewRetryRecoveryPlugin(time.Millisecond, time.Millisecond))
}

// failingClient answers with a full snapshot, except that one capability fails first.
type failingClient struct {
	capability string
	failures   int32
	calls      atomic.Int32
}

func (c *failingClient) Send(context.Context, a2a.A2AMessage) (*a2a.A2AMessage, error) {
	return nil, errors.New("not used")
}

func (c *failingClient) Handoff(ctx context.Context, req a2a.HandoffRequest) (*a2a.HandoffResponse, error) {
	if req.Context.Reason == c.capability && c.calls.Add(1) <= c.failures {
		return nil, errors.New("agent unreachable")
	}
	data, err := json.Marshal(a2a.DiagnosticSnapshot{
		Logs:        []a2a.LogEntry{{Message: "timeout"}},
		Metrics:     map[string]float64{"cpu": 85},
		DeployState: a2a.DeployState{Version: "1.2.3"},
	})
	if err != nil {
		return nil, err
	}
	return &a2a.HandoffResponse{Accepted: true, Artifacts: []a2a.Artifact{{Parts: []a2a.Part{{Type: a2a.PartTypeJSON, Data: data}}}}}, nil
}

func TestDiagnosticsRetryOneFailedHandoff(t *testing.T) {
	client := &failingClient{capability: "fetch_metrics", failures: 1}
	snapshot, err := NewIncidentWorkflowController(workflow.NewInMemoryWorkflowStore(), client, retryPlugins()).
		RunDiagnosticsParallel(context.Background(), testIncident, testAlert)
	if err != nil {
		t.Fatal(err)
	}
	if len(snapshot.Logs) != 1 || snapshot.Metrics["cpu"] != 85 || snapshot.DeployState.Version != "1.2.3" {
		t.Errorf("incomplete snapshot: %+v", snapshot)
	}
}

func TestDiagnosticsKeepWhatSucceeded(t *testing.T) {
	store := workflow.NewInMemoryWorkflowStore()
	client := &failingClient{capability: "fetch_metrics", failures: 100}
	snapshot, err := NewIncidentWorkflowController(store, client, retryPlugins()).
		RunDiagnosticsParallel(context.Background(), testIncident, testAlert)
	if err == nil {
		t.Error("the missing metrics were not reported")
	}
	if len(snapshot.Logs) != 1 || len(snapshot.Metrics) != 0 || snapshot.DeployState.Version != "1.2.3" {
		t.Errorf("unexpected snapshot: %+v", snapshot)
	}
	saved, err := store.Load(context.Background(), "diag-wf-INC-1")
	if err != nil {
		t.Fatal(err)
	}
	if saved.Status != workflow.StepStatusFailed || saved.StepResults["fetch_logs"].Status != workflow.StepStatusCompleted {
		t.Errorf("the failed run was not saved: %+v", saved)
	}
}

func TestDiagnosticsFromTheRealAgent(t *testing.T) {
	const token = "test-token"
	directory := a2a.NewInMemoryAgentDirectory()
	propagator := a2a.NewDefaultSessionPropagator()
	agent := a2a.NewDiagnosticsAgent("diagnostics-agent", directory, propagator)
	srv := httptest.NewServer(a2a.NewA2AServer(agent, propagator, token).Handler())
	defer srv.Close()
	card := agent.GetAgentCard()
	card.Endpoint = srv.URL
	if err := directory.Register(context.Background(), card); err != nil {
		t.Fatal(err)
	}
	client := a2a.NewHTTPA2AClient(directory, time.Second, a2a.RetryPolicy{MaxAttempts: 1}, nil, token)

	snapshot, err := NewIncidentWorkflowController(workflow.NewInMemoryWorkflowStore(), client, nil).
		RunDiagnosticsParallel(context.Background(), testIncident, testAlert)
	if err != nil {
		t.Fatal(err)
	}
	if len(snapshot.Logs) == 0 || len(snapshot.Metrics) == 0 || snapshot.DeployState.Version == "" {
		t.Errorf("incomplete snapshot: %+v", snapshot)
	}
}

func TestTriageAndRefinementAreSaved(t *testing.T) {
	store := workflow.NewInMemoryWorkflowStore()
	ctrl := NewIncidentWorkflowController(store, &failingClient{}, retryPlugins())
	if err := ctrl.RunTriageSequence(context.Background(), testIncident, testAlert); err != nil {
		t.Fatal(err)
	}
	if err := ctrl.RunRefinementLoop(context.Background(), testIncident, testAlert, 10); err != nil {
		t.Fatal(err)
	}
	for id, steps := range map[string]int{"wf-INC-1": 3, "refine-wf-INC-1": 5} {
		saved, err := store.Load(context.Background(), id)
		if err != nil {
			t.Fatal(err)
		}
		if saved.Status != workflow.StepStatusCompleted || len(saved.StepResults) != steps {
			t.Errorf("%s has status %s after %d steps, want %d", id, saved.Status, len(saved.StepResults), steps)
		}
	}
}

// recordingClient keeps the request IDs that the diagnostics send.
type recordingClient struct {
	failingClient
	mu  sync.Mutex
	ids map[string]int
}

func (c *recordingClient) Handoff(ctx context.Context, req a2a.HandoffRequest) (*a2a.HandoffResponse, error) {
	c.mu.Lock()
	c.ids[req.RequestID]++
	c.mu.Unlock()
	return c.failingClient.Handoff(ctx, req)
}

// A retry repeats its request ID; a new run gets new ones, or the server would answer with old data.
func TestEveryDiagnosticsRunAsksAgain(t *testing.T) {
	client := &recordingClient{failingClient: failingClient{capability: "fetch_metrics", failures: 1}, ids: map[string]int{}}
	controller := NewIncidentWorkflowController(workflow.NewInMemoryWorkflowStore(), client, retryPlugins())
	for range 2 {
		if _, err := controller.RunDiagnosticsParallel(context.Background(), testIncident, testAlert); err != nil {
			t.Fatal(err)
		}
		time.Sleep(20 * time.Millisecond) // the clock on Windows moves in steps
	}
	total := 0
	for _, n := range client.ids {
		total += n
	}
	if len(client.ids) != 6 || total != 7 {
		t.Errorf("got %d request IDs in %d calls, want 6 in 7", len(client.ids), total)
	}
}
