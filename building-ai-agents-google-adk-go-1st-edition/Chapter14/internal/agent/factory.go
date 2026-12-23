package agent

import (
	"context"
	"fmt"
	"strings"

	"google.golang.org/adk/v2/tool"
	"google.golang.org/genai"

	"incidentops/internal/config"
	"incidentops/internal/tools"
)

// AgentFactory constructs runtime agents from configuration definitions.
type AgentFactory struct {
	adkConfig *config.ADKConfig
	registry  *tools.Registry
}

// NewAgentFactory creates a factory bound to the specified ADK configuration and tool registry.
func NewAgentFactory(adkConfig *config.ADKConfig, registry *tools.Registry) *AgentFactory {
	return &AgentFactory{
		adkConfig: adkConfig,
		registry:  registry,
	}
}

// BuildTriageAgent constructs a TriageAgent from an AgentDefinition.
// This method maps YAML configuration to the existing ModelConfig builder pattern
// and resolves tool bindings from the registry.
func (af *AgentFactory) BuildTriageAgent(ctx context.Context, def *config.AgentDefinition) (*TriageAgent, error) {
	if ctx.Err() != nil {
		return nil, ctx.Err()
	}

	// Map YAML model variant to internal type
	variant := ModelVariant(def.Model.Variant)
	if variant != Gemini3Flash && variant != Gemini3Pro {
		return nil, fmt.Errorf("unsupported model variant: %s", variant)
	}

	// Build generation parameters from YAML; the API spells its values in upper case
	genParams := GenerationParameters{
		ThinkingLevel:    genai.ThinkingLevel(strings.ToUpper(def.Model.ThinkingLevel)),
		MaxOutputTokens:  def.Model.MaxOutputTokens,
		ResponseMIMEType: def.Model.ResponseMIMEType,
	}

	// Start from the calibrated defaults and apply the thresholds set in YAML
	safety := DefaultIncidentSafety()
	if v := def.Safety.DangerousContent; v != "" {
		safety[genai.HarmCategoryDangerousContent] = SafetyThreshold(strings.ToUpper(v))
	}
	if v := def.Safety.Harassment; v != "" {
		safety[genai.HarmCategoryHarassment] = SafetyThreshold(strings.ToUpper(v))
	}

	// Create model configuration using existing builder from Chapter 6
	modelConfig := NewModelConfig(variant).WithGeneration(genParams).WithSafety(safety)

	// YAML-declared tools are resolved from the registry and bound at build time.
	resolvedTools := make([]tool.Tool, 0, len(def.Tools))
	for _, binding := range def.Tools {
		t, ok := af.registry.Get(binding.Name)
		if !ok {
			return nil, fmt.Errorf("resolving tools: %s is not registered", binding.Name)
		}
		adkTool, err := tools.ToADK(t)
		if err != nil {
			return nil, fmt.Errorf("resolving tools: %w", err)
		}
		resolvedTools = append(resolvedTools, adkTool)
	}

	triageAgent, err := NewConfiguredTriageAgent(ctx, af.adkConfig, modelConfig, def.SystemPrompt, resolvedTools...)
	if err != nil {
		return nil, fmt.Errorf("failed to create triage agent: %w", err)
	}

	return triageAgent, nil
}

// BuildTriageService builds the two-model service from Chapter 6 from one definition.
// The model named in the YAML handles critical incidents; Flash handles the rest.
func (af *AgentFactory) BuildTriageService(ctx context.Context, def *config.AgentDefinition) (*TriageService, error) {
	proAgent, err := af.BuildTriageAgent(ctx, def)
	if err != nil {
		return nil, err
	}

	flashDef := *def
	flashDef.Model.Variant = string(Gemini3Flash)
	flashAgent, err := af.BuildTriageAgent(ctx, &flashDef)
	if err != nil {
		return nil, err
	}

	composer, err := NewPromptComposer()
	if err != nil {
		return nil, err
	}
	return &TriageService{flashAgent: flashAgent, proAgent: proAgent, composer: composer}, nil
}
