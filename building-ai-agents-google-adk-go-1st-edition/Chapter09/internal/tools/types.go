package tools

import (
	"context"
	"encoding/json"
	"time"

	"incidentops/internal/domain"
)

// Query and result types for tool operations.
type AlertHistoryQuery struct {
	ServiceName string    `json:"service_name"`
	Since       time.Time `json:"since"`
	Limit       int       `json:"limit"`
}

type AlertHistoryResult struct {
	Alerts []domain.Alert `json:"alerts"`
	Count  int            `json:"count"`
}

type RunbookQuery struct {
	ServiceName string `json:"service_name"`
	AlertType   string `json:"alert_type"`
}

type Runbook struct {
	ServiceName string    `json:"service_name"`
	Steps       []string  `json:"steps"`
	Escalation  string    `json:"escalation_contact"`
	LastUpdated time.Time `json:"last_updated"`
}

type ServiceHealthQuery struct {
	ServiceName string `json:"service_name"`
	Namespace   string `json:"namespace"`
}

type ServiceHealthResult struct {
	Status     string             `json:"status"`
	Ready      bool               `json:"ready"`
	Replicas   int                `json:"replicas"`
	Metrics    map[string]float64 `json:"metrics"`
	LastDeploy time.Time          `json:"last_deploy"`
}

// Client interfaces abstract external service communication.
type AlertHistoryClient interface {
	Query(ctx context.Context, req AlertHistoryQuery) (*AlertHistoryResult, error)
}

type RunbookClient interface {
	Get(ctx context.Context, req RunbookQuery) (*Runbook, error)
}

type ServiceHealthClient interface {
	Check(ctx context.Context, req ServiceHealthQuery) (*ServiceHealthResult, error)
}

// Tool is the contract every IncidentOps tool implements.
// ToADK (Step 5) turns it into the tool type that ADK accepts.
type Tool interface {
	Name() string
	Description() string
	Parameters() map[string]interface{}
	Execute(ctx context.Context, params json.RawMessage) (interface{}, error)
}
