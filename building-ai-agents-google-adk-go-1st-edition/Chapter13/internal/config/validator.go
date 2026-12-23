package config

import (
	"context"
	"fmt"
	"slices"

	"incidentops/internal/tools"
)

// Values the validator accepts. An empty value keeps the default.
var (
	validVariants       = []string{"gemini-3.8-flash", "gemini-3.1-pro-preview"}
	validThinkingLevels = []string{"", "low", "medium", "high"}
	validThresholds     = []string{"", "block_none", "block_only_high", "block_medium_and_above"}
)

// ConfigValidator defines the contract for configuration validation.
type ConfigValidator interface {
	// Validate checks an agent definition for semantic errors.
	// Returns nil if validation succeeds, or ConfigValidationError if failures exist.
	Validate(ctx context.Context, def *AgentDefinition, registry *tools.Registry) error
}

// YAMLValidator implements semantic validation for AgentDefinition structs.
type YAMLValidator struct{}

// NewYAMLValidator creates a new validator instance.
func NewYAMLValidator() *YAMLValidator {
	return &YAMLValidator{}
}

// Validate performs complete semantic validation of the agent configuration.
func (yv *YAMLValidator) Validate(ctx context.Context, def *AgentDefinition, registry *tools.Registry) error {
	if ctx.Err() != nil {
		return ctx.Err()
	}

	cve := ConfigValidationError{AgentName: def.Name}

	// Validate required fields
	if def.Version == "" {
		cve.Add("version", "required", nil)
	}
	if def.SystemPrompt == "" {
		cve.Add("system_prompt", "required", nil)
	}

	// Validate model parameters
	if !slices.Contains(validVariants, def.Model.Variant) {
		cve.Add("model.variant", "invalid variant", def.Model.Variant)
	}
	if !slices.Contains(validThinkingLevels, def.Model.ThinkingLevel) {
		cve.Add("model.thinking_level", "must be low, medium, or high", def.Model.ThinkingLevel)
	}
	if n := def.Model.MaxOutputTokens; n != 0 && n < 2048 {
		cve.Add("model.max_output_tokens", "must be 2048 or more", n)
	}

	// Validate safety thresholds
	if !slices.Contains(validThresholds, def.Safety.DangerousContent) {
		cve.Add("safety.dangerous_content", "invalid threshold", def.Safety.DangerousContent)
	}
	if !slices.Contains(validThresholds, def.Safety.Harassment) {
		cve.Add("safety.harassment", "invalid threshold", def.Safety.Harassment)
	}

	// Validate tool bindings exist in registry
	seen := make(map[string]bool)
	for i, tool := range def.Tools {
		if tool.Name == "" {
			cve.Add(fmt.Sprintf("tools[%d].name", i), "required", nil)
			continue
		}
		if seen[tool.Name] {
			cve.Add(fmt.Sprintf("tools[%d].name", i), "listed twice", tool.Name)
		}
		seen[tool.Name] = true
		if _, exists := registry.Get(tool.Name); !exists {
			cve.Add(fmt.Sprintf("tools[%d].name", i), "tool not registered", tool.Name)
		}
	}

	if cve.HasErrors() {
		return cve
	}
	return nil
}
