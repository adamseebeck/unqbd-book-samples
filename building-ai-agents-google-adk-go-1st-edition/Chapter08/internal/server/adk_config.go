package server

import (
	"context"
	"fmt"
	"log"

	"incidentops/internal/agent"
	"incidentops/internal/clients"
	"incidentops/internal/config"
	"incidentops/internal/tools"
)

// InitializeADKFromConfig loads the agent definition from YAML, validates it
// against the tool registry, and returns the triage service built from it.
func InitializeADKFromConfig(ctx context.Context, adkCfg *config.ADKConfig) (*agent.TriageService, error) {
	// 1. Initialize the tool registry
	registry := tools.NewRegistry()
	if err := agent.InitializeTools(registry, &clients.Config{
		AlertServiceURL:   getEnv("ALERT_SERVICE_URL", "http://localhost:9001"),
		RunbookServiceURL: getEnv("RUNBOOK_SERVICE_URL", "http://localhost:9002"),
		HealthServiceURL:  getEnv("HEALTH_SERVICE_URL", "http://localhost:9003"),
	}); err != nil {
		return nil, fmt.Errorf("failed to initialize tools: %w", err)
	}

	// 2. Load the agent definition. This is the source of truth for the agent,
	//    its model, its prompt, and its tool bindings.
	loader := config.NewConfigLoader(getEnv("AGENT_CONFIG_DIR", "./config/agents"))
	def, err := loader.Load(ctx, "triage")
	if err != nil {
		return nil, fmt.Errorf("load agent definition: %w", err)
	}

	// 3. Semantic validation against the tool registry and IncidentOps rules
	validator := config.NewYAMLValidator()
	if err := validator.Validate(ctx, def, registry); err != nil {
		return nil, fmt.Errorf("agent definition validation failed: %w", err)
	}

	// 4. Build the agents from the definition
	service, err := agent.NewAgentFactory(adkCfg, registry).BuildTriageService(ctx, def)
	if err != nil {
		return nil, fmt.Errorf("build triage service: %w", err)
	}

	log.Printf("Initialized triage agent %s with config v%s", def.Name, def.Version)
	return service, nil
}
