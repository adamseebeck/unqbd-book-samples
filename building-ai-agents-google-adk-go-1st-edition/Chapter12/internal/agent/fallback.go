package agent

import (
	"context"
	"errors"
	"fmt"
	"log"
	"net/http"
	"slices"

	"google.golang.org/genai"

	"incidentops/internal/domain"
)

// FallbackTrigger is an API error code that justifies a model switch.
type FallbackTrigger int

const (
	TriggerRateLimit   FallbackTrigger = http.StatusTooManyRequests    // 429 RESOURCE_EXHAUSTED
	TriggerUnavailable FallbackTrigger = http.StatusServiceUnavailable // 503 UNAVAILABLE
)

// FallbackPolicy defines fallback behavior.
type FallbackPolicy struct {
	Primary   ModelVariant
	Secondary ModelVariant
	Triggers  []FallbackTrigger
}

// FallbackRunner handles model fallback for resilience.
type FallbackRunner struct {
	primary   *TriageAgent
	secondary *TriageAgent
	policy    FallbackPolicy
}

// NewFallbackRunner creates a runner with primary and backup agents.
func NewFallbackRunner(primary, secondary *TriageAgent, policy FallbackPolicy) *FallbackRunner {
	return &FallbackRunner{
		primary:   primary,
		secondary: secondary,
		policy:    policy,
	}
}

// Run executes with fallback on configured triggers.
func (fr *FallbackRunner) Run(ctx context.Context, prompt string) (domain.TriageResult, error) {
	result, err := runTriage(ctx, fr.primary, prompt)
	if err == nil {
		return result, nil
	}
	if !fr.shouldFallback(err) {
		return domain.TriageResult{}, err
	}
	log.Printf("model fallback to %s: %v", fr.policy.Secondary, errors.Unwrap(err))
	result, err = runTriage(ctx, fr.secondary, prompt)
	if err != nil {
		return domain.TriageResult{}, fmt.Errorf("fallback failed: %w", err)
	}
	return result, nil
}

// shouldFallback looks for the API error inside the ModelError from Chapter 4.
func (fr *FallbackRunner) shouldFallback(err error) bool {
	var apiErr genai.APIError
	if !errors.As(err, &apiErr) {
		return false
	}
	return slices.Contains(fr.policy.Triggers, FallbackTrigger(apiErr.Code))
}

// runTriage runs one prompt on one agent, in a session of its own.
func runTriage(ctx context.Context, agent *TriageAgent, prompt string) (domain.TriageResult, error) {
	session, err := NewAgentSession(ctx)
	if err != nil {
		return domain.TriageResult{}, err
	}
	runner, err := NewAgentRunner(agent, session)
	if err != nil {
		return domain.TriageResult{}, err
	}
	return NewTracedRunner(runner, NewStructuredParser()).Run(ctx, prompt)
}
