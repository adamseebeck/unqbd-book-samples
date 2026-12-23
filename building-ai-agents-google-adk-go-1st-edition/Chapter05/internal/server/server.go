package server

import (
	"context"
	"encoding/json"
	"errors"
	"fmt"
	"log"
	"net/http"
	"time"

	"incidentops/internal/agent"
	"incidentops/internal/clients"
	"incidentops/internal/config"
	"incidentops/internal/domain"
	"incidentops/internal/observability"
	"incidentops/internal/tools"
)

// Server holds the HTTP configuration, routes, and shared ADK components.
type Server struct {
	config         Config
	mux            *http.ServeMux
	triageAgent    *agent.TriageAgent
	promptComposer *agent.PromptComposer
}

// TriageRequest represents the incoming payload.
type TriageRequest struct {
	Incident domain.Incident `json:"incident"`
	Alert    domain.Alert    `json:"alert"`
}

// TriageResult is defined in domain so the agent package can return it
// without importing server.
type TriageResult = domain.TriageResult

// TriageResponse represents the HTTP response.
type TriageResponse struct {
	SessionID string       `json:"session_id"`
	Result    TriageResult `json:"result"`
	Duration  string       `json:"duration"`
}

// HandleAlert processes incoming alerts with structured triage.
// Defined in Chapter 1 and Chapter 3; updated here with tracing integration.
func (s *Server) HandleAlert(w http.ResponseWriter, r *http.Request) {
	ctx := r.Context()

	var req TriageRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		http.Error(w, "invalid request body", http.StatusBadRequest)
		return
	}

	prompt, err := s.promptComposer.Build(req.Incident, req.Alert)
	if err != nil {
		http.Error(w, "failed to compose prompt", http.StatusInternalServerError)
		return
	}

	session, err := agent.NewAgentSession(ctx)
	if err != nil {
		http.Error(w, "failed to create session", http.StatusInternalServerError)
		return
	}

	runner, err := agent.NewAgentRunner(s.triageAgent, session)
	if err != nil {
		http.Error(w, "failed to create runner", http.StatusInternalServerError)
		return
	}
	parser := agent.NewStructuredParser()
	tracedRunner := agent.NewTracedRunner(runner, parser)

	ctx, cancel := context.WithTimeout(ctx, 30*time.Second)
	defer cancel()

	start := time.Now()
	result, err := tracedRunner.Run(ctx, prompt)
	duration := time.Since(start)

	if err != nil {
		status := http.StatusInternalServerError
		var modelErr *agent.ModelError
		if errors.As(err, &modelErr) {
			log.Printf("triage failed: %v", modelErr.Err)
			switch modelErr.Type {
			case agent.ErrorTypeContext:
				status = http.StatusGatewayTimeout
			case agent.ErrorTypeValidation:
				status = http.StatusUnprocessableEntity
			}
		}

		http.Error(w, err.Error(), status)
		return
	}

	resp := TriageResponse{
		SessionID: session.ID(),
		Result:    result,
		Duration:  duration.String(),
	}

	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(http.StatusAccepted)
	json.NewEncoder(w).Encode(resp)
}

// RegisterRoutes configures HTTP handlers.
func (s *Server) RegisterRoutes() {
	s.mux.HandleFunc("/api/v1/alerts", s.HandleAlert)
}

// Handler returns the http.Handler.
func (s *Server) Handler() http.Handler {
	return s.mux
}

// NewServer initializes the server with tracing and ADK components.
// It now returns an error because tracing and ADK setup can fail.
func NewServer(cfg Config) (*Server, error) {
	ctx, cancel := context.WithTimeout(context.Background(), 10*time.Second)
	defer cancel()

	if err := observability.InitializeTracer(ctx, observability.TraceConfig{
		ServiceName:    "incidentops-copilot",
		ServiceVersion: "1.0.0",
		Endpoint:       getEnv("OTEL_EXPORTER_OTLP_ENDPOINT", "localhost:4317"),
		Insecure:       getEnv("OTEL_INSECURE", "true") == "true",
	}); err != nil {
		return nil, fmt.Errorf("initializing tracer: %w", err)
	}

	registry := tools.NewRegistry()
	if err := agent.InitializeTools(registry, &clients.Config{
		AlertServiceURL:   getEnv("ALERT_SERVICE_URL", "http://localhost:9001"),
		RunbookServiceURL: getEnv("RUNBOOK_SERVICE_URL", "http://localhost:9002"),
		HealthServiceURL:  getEnv("HEALTH_SERVICE_URL", "http://localhost:9003"),
	}); err != nil {
		return nil, fmt.Errorf("initializing tools: %w", err)
	}
	adkTools, err := registry.ADKTools()
	if err != nil {
		return nil, fmt.Errorf("adapting tools for ADK: %w", err)
	}

	triageAgent, err := agent.NewTriageAgent(ctx, config.NewADKConfig(), "gemini-3.8-flash", adkTools...)
	if err != nil {
		return nil, fmt.Errorf("initializing triage agent: %w", err)
	}

	promptComposer, err := agent.NewPromptComposer()
	if err != nil {
		return nil, fmt.Errorf("initializing prompt composer: %w", err)
	}

	return &Server{
		config:         cfg,
		triageAgent:    triageAgent,
		promptComposer: promptComposer,
		mux:            http.NewServeMux(),
	}, nil
}
