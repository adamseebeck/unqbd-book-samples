package config

import "time"

// SafetySettingsYAML defines content filtering thresholds.
type SafetySettingsYAML struct {
	DangerousContent string `yaml:"dangerous_content"` // block_none, block_only_high, block_medium_and_above
	Harassment       string `yaml:"harassment"`        // same values
}

// ToolBinding names a registered tool that the agent may call.
type ToolBinding struct {
	Name string `yaml:"name"` // Tool identifier from registry
}

// ModelParametersYAML maps generation configuration to YAML fields.
type ModelParametersYAML struct {
	Variant          string `yaml:"variant"`            // gemini-3.8-flash, gemini-3.1-pro-preview
	ThinkingLevel    string `yaml:"thinking_level"`     // low, medium, high
	MaxOutputTokens  int32  `yaml:"max_output_tokens"`  // Limit for thinking and response together
	ResponseMIMEType string `yaml:"response_mime_type"` // Normally left out, as in Chapter 6
}

// AgentDefinition represents the complete configuration for a single agent.
// This struct maps to the YAML files stored in the configuration directory.
type AgentDefinition struct {
	Version      string              `yaml:"version"`       // Schema version for migrations
	Name         string              `yaml:"name"`          // Unique agent identifier
	Description  string              `yaml:"description"`   // Human-readable purpose
	SystemPrompt string              `yaml:"system_prompt"` // Base instructions for the model
	Tools        []ToolBinding       `yaml:"tools"`         // Bound tool configurations
	Model        ModelParametersYAML `yaml:"model"`         // Generation settings
	Safety       SafetySettingsYAML  `yaml:"safety"`        // Content filtering thresholds
	CreatedAt    time.Time           `yaml:"created_at"`    // Configuration timestamp
}
