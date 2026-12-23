package tools

import (
	"context"
	"encoding/json"
	"fmt"
	"regexp"
)

// namePattern limits what the model can place in a URL path.
var namePattern = regexp.MustCompile(`^[A-Za-z0-9][A-Za-z0-9 ._-]*$`)

// RunbookTool looks up the remediation steps for an alert.
type RunbookTool struct {
	client RunbookClient
}

func NewRunbookTool(client RunbookClient) *RunbookTool {
	return &RunbookTool{client: client}
}

func (t *RunbookTool) Name() string { return "get_runbook" }

func (t *RunbookTool) Description() string {
	return "Retrieves the remediation steps for a type of alert on a service"
}

func (t *RunbookTool) Parameters() map[string]interface{} {
	return map[string]interface{}{
		"type": "object",
		"properties": map[string]interface{}{
			"service_name": map[string]interface{}{"type": "string"},
			"alert_type":   map[string]interface{}{"type": "string"},
		},
		"required": []string{"service_name", "alert_type"},
	}
}

func (t *RunbookTool) Execute(ctx context.Context, params json.RawMessage) (interface{}, error) {
	var query RunbookQuery
	if err := json.Unmarshal(params, &query); err != nil {
		return nil, fmt.Errorf("invalid query parameters: %w", err)
	}
	if !namePattern.MatchString(query.ServiceName) || !namePattern.MatchString(query.AlertType) {
		return nil, fmt.Errorf("service_name and alert_type must be plain names")
	}
	return t.client.Get(ctx, query)
}
