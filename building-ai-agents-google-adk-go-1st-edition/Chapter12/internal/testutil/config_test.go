package testutil

import (
	"context"
	"os"
	"path/filepath"
	"strings"
	"testing"

	"incidentops/internal/config"
	"incidentops/internal/tools"
)

// YAMLTestCase defines a single configuration validation test.
type YAMLTestCase struct {
	Name        string
	FileContent string
	WantErr     bool
	ErrContains string
}

// TestAgentDefinitionValidation uses table-driven tests for YAML loading.
func TestAgentDefinitionValidation(t *testing.T) {
	validator := config.NewYAMLValidator()
	registry := tools.NewRegistry()

	mockTool := NewMockTool("fetch_alert_history", "Fetch alerts", nil, nil, nil)
	if err := registry.Register(mockTool); err != nil {
		t.Fatalf("failed to register mock tool: %v", err)
	}

	golden := NewGoldenFileValidator("testdata/errors")

	cases := []YAMLTestCase{
		{
			Name:        "missing_version",
			FileContent: "name: test-agent\nsystem_prompt: test\n",
			WantErr:     true,
			ErrContains: "version",
		},
		{
			Name:        "missing_system_prompt",
			FileContent: "version: 1.0\nname: test\n",
			WantErr:     true,
			ErrContains: "system_prompt",
		},
		{
			Name:        "invalid_thinking_level",
			FileContent: "version: 1.0\nname: test\nsystem_prompt: test\nmodel:\n  variant: gemini-3.8-flash\n  thinking_level: extreme\n",
			WantErr:     true,
			ErrContains: "thinking_level",
		},
		{
			Name:        "unregistered_tool",
			FileContent: "version: 1.0\nname: test\nsystem_prompt: test\ntools:\n  - name: unknown_tool\n",
			WantErr:     true,
			ErrContains: "not registered",
		},
		{
			Name:        "valid_minimal_config",
			FileContent: "version: 1.0\nname: test\nsystem_prompt: You are a test agent\nmodel:\n  variant: gemini-3.8-flash\n  thinking_level: low\n",
			WantErr:     false,
		},
	}

	for _, tc := range cases {
		t.Run(tc.Name, func(t *testing.T) {
			tmpDir := t.TempDir()
			path := filepath.Join(tmpDir, "agent.yaml")
			if err := os.WriteFile(path, []byte(tc.FileContent), 0644); err != nil {
				t.Fatal(err)
			}

			loader := config.NewConfigLoader(tmpDir)
			def, err := loader.Load(context.Background(), "agent")
			if err != nil && !tc.WantErr {
				t.Fatalf("unexpected load error: %v", err)
			}

			if def != nil {
				err = validator.Validate(context.Background(), def, registry)
			}

			if tc.WantErr {
				if err == nil {
					t.Fatal("expected error")
				}
				if !strings.Contains(err.Error(), tc.ErrContains) {
					t.Errorf("error %q does not contain %q", err.Error(), tc.ErrContains)
				}
				golden.Assert(t, tc.Name, []byte(err.Error()))
			} else if err != nil {
				t.Errorf("unexpected error: %v", err)
			}
		})
	}
}
