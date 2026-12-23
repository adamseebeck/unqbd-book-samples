package a2a

import (
	"encoding/json"
	"time"
)

// HandoffContext carries incident-specific metadata for routing decisions.
type HandoffContext struct {
	IncidentID  string            `json:"incident_id"`
	Severity    string            `json:"severity"`
	SourceAgent AgentID           `json:"source_agent"`
	TargetAgent AgentID           `json:"target_agent"`
	Reason      string            `json:"reason"`
	Urgency     int               `json:"urgency"`
	Metadata    map[string]string `json:"metadata,omitempty"`
}

// HandoffRequest initiates a transfer between agents.
type HandoffRequest struct {
	RequestID     string          `json:"request_id"`
	Context       HandoffContext  `json:"context"`
	Task          Task            `json:"task"`
	SessionData   json.RawMessage `json:"session_data,omitempty"`
	TimeoutMillis int64           `json:"timeout_millis"`
}

// HandoffResponse reports the result of a handoff attempt.
type HandoffResponse struct {
	RequestID   string          `json:"request_id"`
	Accepted    bool            `json:"accepted"`
	TaskID      string          `json:"task_id,omitempty"`
	State       TaskState       `json:"state"`
	Message     string          `json:"message"`
	Artifacts   []Artifact      `json:"artifacts,omitempty"`
	SessionData json.RawMessage `json:"session_data,omitempty"`
	Timestamp   time.Time       `json:"timestamp"`
}
