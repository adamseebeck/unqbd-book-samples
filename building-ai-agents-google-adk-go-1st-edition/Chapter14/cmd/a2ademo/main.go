// cmd/a2ademo/main.go
// End-to-end A2A flow using the official a2a-go module. Both agents run in this
// process for demonstration; in production each would be its own deployment.
package main

import (
	"context"
	"fmt"
	"iter"
	"log"
	"net/http/httptest"
	"time"

	"github.com/a2aproject/a2a-go/v2/a2a"
	"github.com/a2aproject/a2a-go/v2/a2asrv"

	"incidentops/internal/bearer"
	"incidentops/internal/domain"
	"incidentops/internal/handoff"
)

// handlerFunc turns the data in an inbound message into an artifact.
type handlerFunc func(ctx context.Context, data map[string]any) (map[string]any, error)

// Execute reports each stage of the task; it implements a2asrv.AgentExecutorFunc.
func (handle handlerFunc) Execute(ctx context.Context, ec *a2asrv.ExecutorContext) iter.Seq2[a2a.Event, error] {
	return func(yield func(a2a.Event, error) bool) {
		if !yield(a2a.NewSubmittedTask(ec, ec.Message), nil) {
			return
		}
		out, err := handle(ctx, firstData(ec.Message.Parts))
		if err != nil {
			reason := a2a.NewMessageForTask(a2a.MessageRoleAgent, ec, a2a.NewTextPart(err.Error()))
			yield(a2a.NewStatusUpdateEvent(ec, a2a.TaskStateFailed, reason), nil)
			return
		}
		if yield(a2a.NewArtifactEvent(ec, a2a.NewDataPart(out)), nil) {
			yield(a2a.NewStatusUpdateEvent(ec, a2a.TaskStateCompleted, nil), nil)
		}
	}
}

// firstData returns the JSON object in the first data part.
func firstData(parts []*a2a.Part) map[string]any {
	for _, part := range parts {
		if data, ok := part.Data().(map[string]any); ok {
			return data
		}
	}
	return nil
}

// startAgent serves one agent on a free loopback port.
func startAgent(name, skill, token string, handle handlerFunc) *httptest.Server {
	srv := httptest.NewUnstartedServer(nil)
	srv.Config.Handler = handoff.NewAgentServer("http://"+srv.Listener.Addr().String(), token, a2a.AgentCard{
		Name:               name,
		Description:        name,
		DefaultInputModes:  []string{"application/json"},
		DefaultOutputModes: []string{"application/json"},
		Skills:             []a2a.AgentSkill{{ID: skill, Name: skill, Description: skill, Tags: []string{"incidentops"}}},
	}, a2asrv.AgentExecutorFunc(handle.Execute))
	srv.Start()
	return srv
}

func main() {
	ctx, cancel := context.WithTimeout(context.Background(), 2*time.Minute)
	defer cancel()

	token, err := bearer.SharedToken()
	if err != nil {
		log.Fatal(err)
	}

	// 1. Stand up diagnostics and communications as A2A servers.
	diagSrv := startAgent("Diagnostics Agent", "diagnose", token, diagnosticsHandler)
	defer diagSrv.Close()
	commsSrv := startAgent("Communications Agent", "draft_status", token, communicationsHandler)
	defer commsSrv.Close()

	// 2. Triage hands off to diagnostics with the incident payload.
	incident := domain.Incident{
		ID: "INC-42", Title: "Checkout 5xx spike",
		AffectedService: "checkout-api", Severity: domain.SeverityHigh,
	}
	diagResult, err := handoff.SendHandoff(ctx, diagSrv.URL, token, map[string]any{
		"id":               incident.ID,
		"title":            incident.Title,
		"affected_service": incident.AffectedService,
		"severity":         incident.Severity.String(),
	})
	if err != nil {
		log.Fatalf("handoff to diagnostics: %v", err)
	}
	fmt.Printf("diagnostics state=%s artifacts=%d\n",
		diagResult.Status.State, len(diagResult.Artifacts))

	// 3. Diagnostics emitted an artifact; forward its data to communications.
	if len(diagResult.Artifacts) == 0 {
		log.Fatal("diagnostics produced no artifact")
	}
	commsResult, err := handoff.SendHandoff(ctx, commsSrv.URL, token, firstData(diagResult.Artifacts[0].Parts))
	if err != nil {
		log.Fatalf("handoff to communications: %v", err)
	}
	fmt.Printf("communications state=%s\n", commsResult.Status.State)
	for _, artifact := range commsResult.Artifacts {
		fmt.Println(firstData(artifact.Parts)["status_update"])
	}
}

// diagnosticsHandler would normally run in a separate service. It reads the
// incident from the inbound message and returns a snapshot of the service.
func diagnosticsHandler(ctx context.Context, incident map[string]any) (map[string]any, error) {
	service, _ := incident["affected_service"].(string)
	if service == "" {
		return nil, fmt.Errorf("affected_service is required")
	}
	return map[string]any{
		"service":    service,
		"incident":   incident["id"],
		"error_rate": 0.12,
		"top_errors": []string{"connection reset", "timeout"},
	}, nil
}

// communicationsHandler drafts a status update from the diagnostic snapshot.
func communicationsHandler(ctx context.Context, snapshot map[string]any) (map[string]any, error) {
	status := fmt.Sprintf(
		"Investigating elevated error rate on %v. Top errors: %v. "+
			"Updates every 15 minutes.",
		snapshot["service"], snapshot["top_errors"],
	)
	return map[string]any{"status_update": status}, nil
}
