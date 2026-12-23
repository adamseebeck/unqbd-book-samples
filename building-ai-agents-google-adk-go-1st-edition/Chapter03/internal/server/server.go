// internal/server/server.go
package server

import (
	"context"
	"encoding/json"
	"fmt"
	"net/http"
	"strings"
	"time"

	"incidentops/internal/agent"
	"incidentops/internal/config"
	"incidentops/internal/domain"
)

// Server holds the HTTP configuration and routes.
type Server struct {
	config Config
	mux    *http.ServeMux
}

// TriageRequest represents the incoming payload.
type TriageRequest struct {
	Incident domain.Incident `json:"incident"`
	Alert    domain.Alert    `json:"alert"`
}

// TriageResult represents structured model output.
type TriageResult struct {
	Assessment string   `json:"assessment"`
	Severity   string   `json:"severity"`
	NextSteps  []string `json:"next_steps"`
}

// TriageResponse represents the HTTP response.
type TriageResponse struct {
	SessionID string       `json:"session_id"`
	Result    TriageResult `json:"result"`
	Duration  string       `json:"duration"`
}

// sharedADKResources holds the initialized ADK components.
var sharedADKResources struct {
	agent    *agent.TriageAgent
	composer *agent.PromptComposer
}

// HandleAlert processes alert triage requests through the ADK runtime.
func (s *Server) HandleAlert(w http.ResponseWriter, r *http.Request) {
	ctx := r.Context()

	var req TriageRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		http.Error(w, "invalid request body", http.StatusBadRequest)
		return
	}

	prompt, err := sharedADKResources.composer.Build(req.Incident, req.Alert)
	if err != nil {
		http.Error(w, err.Error(), http.StatusInternalServerError)
		return
	}

	// Create isolated session for this request
	session, err := agent.NewAgentSession(ctx)
	if err != nil {
		http.Error(w, err.Error(), http.StatusInternalServerError)
		return
	}

	// Create runner bound to shared agent and isolated session
	runner, err := agent.NewAgentRunner(sharedADKResources.agent, session)
	if err != nil {
		http.Error(w, err.Error(), http.StatusInternalServerError)
		return
	}

	// Enforce timeout to prevent hanging requests
	ctx, cancel := context.WithTimeout(ctx, 30*time.Second)
	defer cancel()

	start := time.Now()
	event, err := runner.Run(ctx, prompt)
	if err != nil {
		http.Error(w, err.Error(), http.StatusInternalServerError)
		return
	}

	// The final event carries the model's answer as a list of content parts
	var assessment strings.Builder
	if event != nil && event.Content != nil {
		for _, part := range event.Content.Parts {
			assessment.WriteString(part.Text)
		}
	}

	resp := TriageResponse{
		SessionID: session.ID(),
		Result:    TriageResult{Assessment: assessment.String()},
		Duration:  time.Since(start).String(),
	}

	w.Header().Set("Content-Type", "application/json")
	json.NewEncoder(w).Encode(resp)
}

// InitializeADK creates shared ADK resources.
func InitializeADK(ctx context.Context, adkCfg *config.ADKConfig) error {
	triageAgent, err := agent.NewTriageAgent(ctx, adkCfg, "gemini-3.8-flash")
	if err != nil {
		return fmt.Errorf("initializing agent: %w", err)
	}

	composer, err := agent.NewPromptComposer()
	if err != nil {
		return fmt.Errorf("initializing composer: %w", err)
	}

	sharedADKResources.agent = triageAgent
	sharedADKResources.composer = composer
	return nil
}

// RegisterRoutes configures HTTP handlers.
func (s *Server) RegisterRoutes() {
	s.mux.HandleFunc("/api/v1/alerts", s.HandleAlert)
}

// Handler returns the http.Handler.
func (s *Server) Handler() http.Handler {
	return s.mux
}

// NewServer initializes the HTTP server.
func NewServer(cfg Config) *Server {
	return &Server{
		config: cfg,
		mux:    http.NewServeMux(),
	}
}
