package a2a

import (
	"context"
	"encoding/json"
	"errors"
	"fmt"
	"time"

	"incidentops/internal/domain"
)

// LogEntry represents a single log line.
type LogEntry struct {
	Timestamp time.Time `json:"timestamp"`
	Level     string    `json:"level"`
	Message   string    `json:"message"`
	Source    string    `json:"source"`
}

// DeployState captures deployment metadata.
type DeployState struct {
	Version   string    `json:"version"`
	Replicas  int       `json:"replicas"`
	Ready     bool      `json:"ready"`
	UpdatedAt time.Time `json:"updated_at"`
}

// DiagnosticSnapshot contains recent logs, metrics summaries, and deployment state.
type DiagnosticSnapshot struct {
	IncidentID  string             `json:"incident_id"`
	ServiceName string             `json:"service_name"`
	Logs        []LogEntry         `json:"logs"`
	Metrics     map[string]float64 `json:"metrics"`
	DeployState DeployState        `json:"deploy_state"`
	CollectedAt time.Time          `json:"collected_at"`
}

// AgentTask represents triage, diagnostics, communications, or approval work.
type AgentTask struct {
	Type         string          `json:"type"`
	Incident     domain.Incident `json:"incident"`
	Alert        domain.Alert    `json:"alert"`
	Instructions string          `json:"instructions"`
	Deadline     time.Time       `json:"deadline"`
}

// decodeTask checks that a handoff is meant for this agent and returns its task.
func decodeTask(id AgentID, taskType string, req HandoffRequest) (AgentTask, error) {
	var task AgentTask
	if req.Context.TargetAgent != id {
		return task, fmt.Errorf("agent ID mismatch: expected %s, got %s", id, req.Context.TargetAgent)
	}
	if len(req.Task.Parts) == 0 {
		return task, errors.New("no task parts provided")
	}
	part := req.Task.Parts[0]
	if part.Type != PartTypeJSON || part.ContentType != "application/json" {
		return task, errors.New("expected JSON task payload")
	}
	if err := json.Unmarshal(part.Data, &task); err != nil {
		return task, fmt.Errorf("failed to decode task: %w", err)
	}
	if task.Type != taskType {
		return task, fmt.Errorf("unsupported task type: %s", task.Type)
	}
	return task, nil
}

// reject answers a handoff that the agent does not take.
func reject(req HandoffRequest, reason error) *HandoffResponse {
	return &HandoffResponse{
		RequestID: req.RequestID,
		Accepted:  false,
		State:     TaskStateFailed,
		Message:   reason.Error(),
		Timestamp: time.Now().UTC(),
	}
}

// accept answers a handoff and returns result as a JSON artifact.
func accept(req HandoffRequest, message string, result any) (*HandoffResponse, error) {
	data, err := json.Marshal(result)
	if err != nil {
		return nil, fmt.Errorf("marshal artifact: %w", err)
	}
	artifact := Artifact{
		ID:        generateID("art"),
		TaskID:    req.Task.ID,
		CreatedAt: time.Now(),
		Parts:     []Part{{Type: PartTypeJSON, ContentType: "application/json", Data: data}},
	}
	return &HandoffResponse{
		RequestID: req.RequestID,
		Accepted:  true,
		TaskID:    generateID("task"),
		State:     TaskStateWorking,
		Message:   message,
		Artifacts: []Artifact{artifact},
		Timestamp: time.Now().UTC(),
	}, nil
}

// acknowledge answers an A2A message addressed to this agent.
func acknowledge(id AgentID, msg A2AMessage) (*A2AMessage, error) {
	if msg.Target != id {
		return nil, fmt.Errorf("message target mismatch: expected %s, got %s", id, msg.Target)
	}
	return &A2AMessage{
		Version:   "1.0",
		ID:        generateID("msg"),
		Source:    id,
		Target:    msg.Source,
		Timestamp: time.Now().UTC(),
		Task: Task{
			ID:        generateID("task"),
			State:     TaskStateCompleted,
			SessionID: msg.Task.SessionID,
			ParentID:  msg.Task.ID,
			CreatedAt: time.Now().UTC(),
			UpdatedAt: time.Now().UTC(),
		},
	}, nil
}

// DiagnosticsAgent gathers system state for incidents.
type DiagnosticsAgent struct {
	id         AgentID
	directory  AgentDirectory
	propagator SessionPropagator
}

// NewDiagnosticsAgent creates a diagnostics specialist.
func NewDiagnosticsAgent(id AgentID, directory AgentDirectory, propagator SessionPropagator) *DiagnosticsAgent {
	return &DiagnosticsAgent{
		id:         id,
		directory:  directory,
		propagator: propagator,
	}
}

// GetAgentCard returns the agent's metadata.
func (a *DiagnosticsAgent) GetAgentCard() AgentCard {
	return AgentCard{
		ID:          a.id,
		Name:        "diagnostics-agent",
		Description: "Gathers logs, metrics, and deployment state for incidents",
		Endpoint:    "", // Set during registration
		Capabilities: []Capability{
			{
				Name:        "collect_diagnostics",
				Description: "Collect diagnostic data for a service",
				Parameters: map[string]interface{}{
					"type": "object",
					"properties": map[string]interface{}{
						"service_name": map[string]string{"type": "string"},
						"namespace":    map[string]string{"type": "string"},
					},
					"required": []string{"service_name"},
				},
			},
		},
		ContentTypes: []string{"application/json"},
		UpdatedAt:    time.Now().UTC(),
	}
}

// HandleMessage processes A2A messages.
func (a *DiagnosticsAgent) HandleMessage(ctx context.Context, msg A2AMessage) (*A2AMessage, error) {
	return acknowledge(a.id, msg)
}

// HandleHandoff processes incoming handoff requests.
func (a *DiagnosticsAgent) HandleHandoff(ctx context.Context, req HandoffRequest) (*HandoffResponse, error) {
	task, err := decodeTask(a.id, "diagnostics", req)
	if err != nil {
		return reject(req, err), nil
	}

	// The server has stored the session that traveled with the request.
	note := "Diagnostic collection initiated"
	if session, err := a.propagator.Extract(ctx, req.Task.SessionID); err == nil {
		note = fmt.Sprintf("%s with %d earlier turns", note, len(session.History))
	}

	snapshot := DiagnosticSnapshot{
		IncidentID:  task.Incident.ID,
		ServiceName: task.Incident.AffectedService,
		Logs: []LogEntry{
			{Timestamp: time.Now(), Level: "INFO", Message: note, Source: "diagnostics-agent"},
		},
		Metrics: map[string]float64{
			"cpu_usage":    45.2,
			"memory_usage": 78.5,
		},
		DeployState: DeployState{
			Version:   "1.2.3",
			Replicas:  3,
			Ready:     true,
			UpdatedAt: time.Now().Add(-2 * time.Hour),
		},
		CollectedAt: time.Now(),
	}

	return accept(req, "diagnostics collection initiated", snapshot)
}

// CommunicationsAgent drafts status updates and customer notifications.
type CommunicationsAgent struct {
	id         AgentID
	directory  AgentDirectory
	propagator SessionPropagator
}

// NewCommunicationsAgent creates a communications specialist.
func NewCommunicationsAgent(id AgentID, directory AgentDirectory, propagator SessionPropagator) *CommunicationsAgent {
	return &CommunicationsAgent{
		id:         id,
		directory:  directory,
		propagator: propagator,
	}
}

// GetAgentCard returns the agent's metadata.
func (a *CommunicationsAgent) GetAgentCard() AgentCard {
	return AgentCard{
		ID:          a.id,
		Name:        "communications-agent",
		Description: "Drafts internal and customer-facing incident updates",
		Endpoint:    "", // Set during registration
		Capabilities: []Capability{
			{Name: "draft_status_update", Description: "Draft a status update for an incident"},
			{Name: "draft_customer_notification", Description: "Draft customer-facing incident notification"},
		},
		ContentTypes: []string{"application/json", "text/markdown"},
		UpdatedAt:    time.Now().UTC(),
	}
}

// HandleMessage processes A2A messages.
func (a *CommunicationsAgent) HandleMessage(ctx context.Context, msg A2AMessage) (*A2AMessage, error) {
	return acknowledge(a.id, msg)
}

// HandleHandoff processes incoming handoff requests.
func (a *CommunicationsAgent) HandleHandoff(ctx context.Context, req HandoffRequest) (*HandoffResponse, error) {
	task, err := decodeTask(a.id, "communications", req)
	if err != nil {
		return reject(req, err), nil
	}

	return accept(req, "communications drafting initiated", map[string]string{
		"status_update": fmt.Sprintf("Investigating %s on %s.", task.Incident.Title, task.Incident.AffectedService),
	})
}
