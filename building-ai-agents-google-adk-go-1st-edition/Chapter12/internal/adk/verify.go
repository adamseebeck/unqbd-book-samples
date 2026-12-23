package adk

import (
	"context"
	"fmt"

	"google.golang.org/adk/v2/agent"
	"google.golang.org/adk/v2/agent/llmagent"
	"google.golang.org/adk/v2/model/gemini"
	"google.golang.org/adk/v2/runner"
	"google.golang.org/adk/v2/session"
	"incidentops/internal/config"
)

func VerifyInstallation(ctx context.Context, cfg *config.ADKConfig) error {
	if cfg == nil {
		return fmt.Errorf("ADK configuration is nil")
	}

	if err := cfg.Validate(); err != nil {
		return fmt.Errorf("configuration validation failed: %w", err)
	}

	// Referencing one symbol from each package makes the compiler prove
	// that every ADK import resolves.
	var _ agent.Agent
	_ = llmagent.New
	_ = runner.New
	_ = session.InMemoryService
	_ = gemini.NewModel

	select {
	case <-ctx.Done():
		return ctx.Err()
	default:
		return nil
	}
}
