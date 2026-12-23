// internal/server/server.go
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
	config        Config
	mux           *http.ServeMux
	triageService *agent.TriageService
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
	Result   TriageResult `json:"result"`
	Duration string       `json:"duration"`
}

// HandleAlert processes incoming alerts with structured triage.
// The triage service picks the model; its runs are traced by TracedRunner.
func (s *Server) HandleAlert(w http.ResponseWriter, r *http.Request) {
	ctx := r.Context()

	var req TriageRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		http.Error(w, "invalid request body", http.StatusBadRequest)
		return
	}

	ctx, cancel := context.WithTimeout(ctx, 30*time.Second)
	defer cancel()

	start := time.Now()
	result, err := s.triageService.ExecuteTriage(ctx, req.Incident, req.Alert)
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
		Result:   result,
		Duration: duration.String(),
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

	triageService, err := agent.NewTriageService(ctx, config.NewADKConfig(), adkTools...)
	if err != nil {
		return nil, fmt.Errorf("initializing triage service: %w", err)
	}

	return &Server{
		config:        cfg,
		triageService: triageService,
		mux:           http.NewServeMux(),
	}, nil
}
