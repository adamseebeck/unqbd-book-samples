package agent

import (
	"fmt"
	"net/url"
	"time"

	"incidentops/internal/clients"
	"incidentops/internal/tools"
)

// InitializeTools creates and registers all tools with the registry.
func InitializeTools(registry *tools.Registry, cfg *clients.Config) error {
	for _, base := range []string{cfg.AlertServiceURL, cfg.RunbookServiceURL, cfg.HealthServiceURL} {
		if u, err := url.Parse(base); err != nil || u.Host == "" {
			return fmt.Errorf("invalid service URL %q", base)
		}
	}

	retryCfg := clients.RetryConfig{MaxAttempts: 3, BaseDelay: 100 * time.Millisecond, MaxDelay: 2 * time.Second}

	alertClient := clients.NewHTTPAlertHistoryClient(cfg.AlertServiceURL, retryCfg)
	runbookClient := clients.NewHTTPRunbookClient(cfg.RunbookServiceURL, retryCfg)
	healthClient := clients.NewHTTPServiceHealthClient(cfg.HealthServiceURL, retryCfg)

	if err := registry.Register(tools.NewToolExecutionTracer(tools.NewAlertHistoryTool(alertClient))); err != nil {
		return fmt.Errorf("registering alert tool: %w", err)
	}
	if err := registry.Register(tools.NewToolExecutionTracer(tools.NewRunbookTool(runbookClient))); err != nil {
		return fmt.Errorf("registering runbook tool: %w", err)
	}
	if err := registry.Register(tools.NewToolExecutionTracer(tools.NewServiceHealthTool(healthClient))); err != nil {
		return fmt.Errorf("registering health tool: %w", err)
	}
	return nil
}
