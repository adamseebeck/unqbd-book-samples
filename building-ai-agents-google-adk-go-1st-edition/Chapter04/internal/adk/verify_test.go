package adk

import (
	"context"
	"testing"

	"incidentops/internal/config"
)

func TestVerifyInstallation_ValidStudioConfig(t *testing.T) {
	cfg := &config.ADKConfig{
		APIKey:      "test-key-studio",
		UseVertexAI: false,
	}

	ctx := context.Background()
	err := VerifyInstallation(ctx, cfg)

	if err != nil {
		t.Errorf("expected success for valid Studio config, got %v", err)
	}
}

func TestVerifyInstallation_ValidVertexConfig(t *testing.T) {
	cfg := &config.ADKConfig{
		ProjectID:   "test-project",
		Location:    "global",
		UseVertexAI: true,
	}

	ctx := context.Background()
	err := VerifyInstallation(ctx, cfg)

	if err != nil {
		t.Errorf("expected success for valid Vertex config, got %v", err)
	}
}

func TestVerifyInstallation_NilConfig(t *testing.T) {
	ctx := context.Background()
	err := VerifyInstallation(ctx, nil)

	if err == nil {
		t.Error("expected error for nil config")
	}
}
