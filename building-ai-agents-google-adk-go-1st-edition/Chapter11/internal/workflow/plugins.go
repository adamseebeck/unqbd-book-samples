package workflow

import (
	"context"
	"errors"
	"fmt"
	"sync"
	"time"
)

type RecoveryPlugin interface {
	Execute(ctx *WorkflowContext, step WorkflowStep, executor StepExecutor) (StepResult, error)
}

type RetryRecoveryPlugin struct {
	baseDelay time.Duration
	maxDelay  time.Duration
}

func NewRetryRecoveryPlugin(baseDelay, maxDelay time.Duration) *RetryRecoveryPlugin {
	return &RetryRecoveryPlugin{baseDelay: baseDelay, maxDelay: maxDelay}
}

func (rp *RetryRecoveryPlugin) Execute(ctx *WorkflowContext, step WorkflowStep, executor StepExecutor) (StepResult, error) {
	if !step.Retryable {
		return executor.Execute(ctx)
	}

	var lastErr error
	delay := rp.baseDelay

	for attempt := 0; attempt <= step.MaxRetries; attempt++ {
		result, err := executor.Execute(ctx)
		if err == nil || result.Status == StepStatusPending {
			return result, err // done, or waiting for something a retry cannot supply
		}
		lastErr = err

		if attempt < step.MaxRetries {
			select {
			case <-ctx.Done():
				return StepResult{}, ctx.Err()
			case <-time.After(delay):
				delay *= 2
				if delay > rp.maxDelay {
					delay = rp.maxDelay
				}
			}
		}
	}
	return StepResult{}, fmt.Errorf("exhausted %d retries: %w", step.MaxRetries, lastErr)
}

type CircuitBreakerRecoveryPlugin struct {
	mu              sync.RWMutex
	failures        map[string]int
	threshold       int
	resetTimeout    time.Duration
	lastFailureTime map[string]time.Time
}

func NewCircuitBreakerRecoveryPlugin(threshold int, resetTimeout time.Duration) *CircuitBreakerRecoveryPlugin {
	return &CircuitBreakerRecoveryPlugin{
		failures:        make(map[string]int),
		threshold:       threshold,
		resetTimeout:    resetTimeout,
		lastFailureTime: make(map[string]time.Time),
	}
}

func (cb *CircuitBreakerRecoveryPlugin) Execute(ctx *WorkflowContext, step WorkflowStep, executor StepExecutor) (StepResult, error) {
	cb.mu.Lock()
	if cb.failures[step.Name] >= cb.threshold {
		lastFail := cb.lastFailureTime[step.Name]
		if time.Since(lastFail) < cb.resetTimeout {
			cb.mu.Unlock()
			return StepResult{}, fmt.Errorf("circuit breaker open for step %s", step.Name)
		}
		cb.failures[step.Name] = 0
	}
	cb.mu.Unlock()

	result, err := executor.Execute(ctx)

	cb.mu.Lock()
	if err == nil || result.Status == StepStatusPending {
		cb.failures[step.Name] = 0
	} else if !errors.Is(err, context.Canceled) { // a caller who left is no failure
		cb.failures[step.Name]++
		cb.lastFailureTime[step.Name] = time.Now()
	}
	cb.mu.Unlock()

	return result, err
}

type PluginChain struct {
	plugins []RecoveryPlugin
}

func NewPluginChain(plugins ...RecoveryPlugin) *PluginChain {
	return &PluginChain{plugins: plugins}
}

// Wrap returns the step with the chain's recovery behavior applied to its
// executor, so any orchestrator can run it.
func (pc *PluginChain) Wrap(step WorkflowStep) WorkflowStep {
	if pc == nil {
		return step
	}
	wrapped := step
	for i := len(pc.plugins) - 1; i >= 0; i-- {
		wrapped.Executor = &pluginExecutor{plugin: pc.plugins[i], step: step, next: wrapped.Executor}
	}
	return wrapped
}

func (pc *PluginChain) Execute(ctx *WorkflowContext, step WorkflowStep) (StepResult, error) {
	ctx.StepName = step.Name
	return pc.Wrap(step).Executor.Execute(ctx)
}

type pluginExecutor struct {
	plugin RecoveryPlugin
	step   WorkflowStep
	next   StepExecutor
}

func (pe *pluginExecutor) Execute(ctx *WorkflowContext) (StepResult, error) {
	return pe.plugin.Execute(ctx, pe.step, pe.next)
}

func (pe *pluginExecutor) Name() string { return pe.step.Name }
