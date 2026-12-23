package a2a

import (
	"encoding/json"
	"time"
)

// PartType distinguishes content categories.
type PartType string

const (
	PartTypeText    PartType = "text"
	PartTypeJSON    PartType = "json"
	PartTypeBinary  PartType = "binary"
	PartTypeError   PartType = "error"
	PartTypeSession PartType = "session"
)

// Part carries typed content within messages.
type Part struct {
	Type        PartType          `json:"type"`
	ContentType string            `json:"content_type"`
	Data        json.RawMessage   `json:"data"`
	Metadata    map[string]string `json:"metadata,omitempty"`
}

// Artifact represents output produced by an agent.
type Artifact struct {
	ID        string            `json:"id"`
	TaskID    string            `json:"task_id"`
	Parts     []Part            `json:"parts"`
	CreatedAt time.Time         `json:"created_at"`
	Metadata  map[string]string `json:"metadata,omitempty"`
}

// TaskState tracks the lifecycle of an A2A task.
type TaskState string

const (
	TaskStateSubmitted     TaskState = "submitted"
	TaskStateWorking       TaskState = "working"
	TaskStateInputRequired TaskState = "input-required"
	TaskStateCompleted     TaskState = "completed"
	TaskStateFailed        TaskState = "failed"
	TaskStateCanceled      TaskState = "canceled"
)

// Task represents a unit of work exchanged between agents.
type Task struct {
	ID            string            `json:"id"`
	State         TaskState         `json:"state"`
	SessionID     string            `json:"session_id"`
	ParentID      string            `json:"parent_id,omitempty"`
	Parts         []Part            `json:"parts"`
	Artifacts     []Artifact        `json:"artifacts,omitempty"`
	CreatedAt     time.Time         `json:"created_at"`
	UpdatedAt     time.Time         `json:"updated_at"`
	TimeoutMillis int64             `json:"timeout_millis,omitempty"`
	Metadata      map[string]string `json:"metadata,omitempty"`
}

// A2AMessage wraps tasks for transport.
type A2AMessage struct {
	Version   string    `json:"version"`
	ID        string    `json:"id"`
	Source    AgentID   `json:"source"`
	Target    AgentID   `json:"target"`
	Task      Task      `json:"task"`
	Timestamp time.Time `json:"timestamp"`
	Signature string    `json:"signature,omitempty"`
}
