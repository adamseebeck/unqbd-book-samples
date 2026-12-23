package tools

import (
	"context"
	"encoding/json"
	"fmt"
)

// AlertHistoryTool wraps the alert history client for ADK integration.
type AlertHistoryTool struct {
	client AlertHistoryClient
}

func NewAlertHistoryTool(client AlertHistoryClient) *AlertHistoryTool {
	return &AlertHistoryTool{client: client}
}

func (t *AlertHistoryTool) Name() string {
	return "fetch_alert_history"
}

func (t *AlertHistoryTool) Description() string {
	return "Retrieves historical alerts for a service within a time window"
}

func (t *AlertHistoryTool) Parameters() map[string]interface{} {
	return map[string]interface{}{
		"type": "object",
		"properties": map[string]interface{}{
			"service_name": map[string]interface{}{
				"type":        "string",
				"description": "Name of the service to query",
			},
			"since": map[string]interface{}{
				"type":        "string",
				"format":      "date-time",
				"description": "Start time (RFC 3339, such as 2026-04-01T00:00:00Z)",
			},
			"limit": map[string]interface{}{
				"type":        "integer",
				"description": "Maximum number of alerts to return",
				"default":     10,
			},
		},
		"required": []string{"service_name"},
	}
}

func (t *AlertHistoryTool) Execute(ctx context.Context, params json.RawMessage) (interface{}, error) {
	var query AlertHistoryQuery
	if err := json.Unmarshal(params, &query); err != nil {
		return nil, fmt.Errorf("invalid query parameters: %w", err)
	}
	if query.ServiceName == "" {
		return nil, fmt.Errorf("service_name is required")
	}
	if query.Limit <= 0 || query.Limit > 100 {
		query.Limit = 10
	}
	return t.client.Query(ctx, query)
}
