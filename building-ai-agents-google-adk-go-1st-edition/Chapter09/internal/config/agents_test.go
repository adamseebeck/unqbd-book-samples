package config_test

import (
	"context"
	"testing"

	"incidentops/internal/agent"
	"incidentops/internal/clients"
	"incidentops/internal/config"
	"incidentops/internal/tools"
)

// TestAgentFiles loads and validates every agent file without calling Gemini.
func TestAgentFiles(t *testing.T) {
	registry := tools.NewRegistry()
	// The addresses only have to be valid; the test calls none of them.
	if err := agent.InitializeTools(registry, &clients.Config{
		AlertServiceURL:   "http://alerts.example",
		RunbookServiceURL: "http://runbooks.example",
		HealthServiceURL:  "http://health.example",
	}); err != nil {
		t.Fatal(err)
	}

	loader := config.NewConfigLoader("../../config/agents")
	names, err := loader.List()
	if err != nil {
		t.Fatal(err)
	}
	if len(names) == 0 {
		t.Fatal("no agent files found")
	}

	for _, name := range names {
		t.Run(name, func(t *testing.T) {
			def, err := loader.Load(context.Background(), name)
			if err != nil {
				t.Fatal(err)
			}
			if err := config.NewYAMLValidator().Validate(context.Background(), def, registry); err != nil {
				t.Fatal(err)
			}
		})
	}
}
