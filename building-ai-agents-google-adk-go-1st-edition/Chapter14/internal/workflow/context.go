package workflow

import (
	"context"
	"time"
)

type StepStatus string

const (
	StepStatusPending   StepStatus = "pending"
	StepStatusRunning   StepStatus = "running"
	StepStatusCompleted StepStatus = "completed"
	StepStatusFailed    StepStatus = "failed"
)

type StepResult struct {
	Name     string
	Status   StepStatus
	Output   interface{}
	Error    error  `json:"-"`
	Reason   string `json:",omitempty"`
	Duration time.Duration
}

type WorkflowState struct {
	ID                string                 `json:"id"`
	IncidentID        string                 `json:"incident_id"`
	Status            StepStatus             `json:"status"`
	StepResults       map[string]StepResult  `json:"step_results"`
	SessionData       map[string]interface{} `json:"session_data"`
	TerminationReason string                 `json:"termination_reason,omitempty"`
	CreatedAt         time.Time              `json:"created_at"`
	UpdatedAt         time.Time              `json:"updated_at"`
}

type WorkflowContext struct {
	context.Context
	State      WorkflowState
	IncidentID string
	SessionID  string
	SharedData map[string]interface{}
	StepName   string        // the step that is running; runStep sets it
	Store      WorkflowStore // when set, progress is saved after every step
}
