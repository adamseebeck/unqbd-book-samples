package agent

import (
	"context"
	"fmt"

	"google.golang.org/adk/v2/tool"
	"google.golang.org/genai"

	"incidentops/internal/config"
	"incidentops/internal/domain"
)

// TriageService encapsulates the dual-model strategy.
type TriageService struct {
	flashAgent *TriageAgent
	proAgent   *TriageAgent
	composer   *PromptComposer
}

// NewTriageService initializes both model variants with the same settings and tools.
func NewTriageService(ctx context.Context, adkCfg *config.ADKConfig, tools ...tool.Tool) (*TriageService, error) {
	params := GenerationParameters{ThinkingLevel: genai.ThinkingLevelLow, MaxOutputTokens: 2048}
	safety := DefaultIncidentSafety()

	proAgent, err := NewConfiguredTriageAgent(ctx, adkCfg,
		NewModelConfig(Gemini3Pro).WithGeneration(params).WithSafety(safety), defaultInstruction, tools...)
	if err != nil {
		return nil, fmt.Errorf("building pro agent: %w", err)
	}

	flashAgent, err := NewConfiguredTriageAgent(ctx, adkCfg,
		NewModelConfig(Gemini3Flash).WithGeneration(params).WithSafety(safety), defaultInstruction, tools...)
	if err != nil {
		return nil, fmt.Errorf("building flash agent: %w", err)
	}

	composer, err := NewPromptComposer()
	if err != nil {
		return nil, err
	}

	return &TriageService{
		flashAgent: flashAgent,
		proAgent:   proAgent,
		composer:   composer,
	}, nil
}

// ExecuteTriage routes by severity and applies fallback for critical incidents.
func (s *TriageService) ExecuteTriage(ctx context.Context, inc domain.Incident, alert domain.Alert) (domain.TriageResult, error) {
	prompt, err := s.composer.Build(inc, alert)
	if err != nil {
		return domain.TriageResult{}, err
	}

	if inc.Severity == domain.SeverityCritical {
		policy := FallbackPolicy{
			Primary:   Gemini3Pro,
			Secondary: Gemini3Flash,
			Triggers:  []FallbackTrigger{TriggerRateLimit, TriggerUnavailable},
		}
		runner := NewFallbackRunner(s.proAgent, s.flashAgent, policy)
		return runner.Run(ctx, prompt)
	}

	return runTriage(ctx, s.flashAgent, prompt)
}
