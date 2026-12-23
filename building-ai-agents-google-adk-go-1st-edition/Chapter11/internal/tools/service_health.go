package tools

import (
	"context"
	"encoding/json"
	"fmt"
)

// ServiceHealthTool checks the current state of a service.
type ServiceHealthTool struct {
	client ServiceHealthClient
}

func NewServiceHealthTool(client ServiceHealthClient) *ServiceHealthTool {
	return &ServiceHealthTool{client: client}
}

func (t *ServiceHealthTool) Name() string { return "check_service_health" }

func (t *ServiceHealthTool) Description() string {
	return "Checks the current health, replicas, and last deploy of a service"
}

func (t *ServiceHealthTool) Parameters() map[string]interface{} {
	return map[string]interface{}{
		"type": "object",
		"properties": map[string]interface{}{
			"service_name": map[string]interface{}{"type": "string"},
			"namespace":    map[string]interface{}{"type": "string", "default": "production"},
		},
		"required": []string{"service_name"},
	}
}

func (t *ServiceHealthTool) Execute(ctx context.Context, params json.RawMessage) (interface{}, error) {
	var query ServiceHealthQuery
	if err := json.Unmarshal(params, &query); err != nil {
		return nil, fmt.Errorf("invalid query parameters: %w", err)
	}
	if query.Namespace == "" {
		query.Namespace = "production"
	}
	if !namePattern.MatchString(query.ServiceName) || !namePattern.MatchString(query.Namespace) {
		return nil, fmt.Errorf("service_name and namespace must be plain names")
	}
	return t.client.Check(ctx, query)
}
