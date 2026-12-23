package workflow

import (
	"fmt"
	"time"
)

type LoopCondition interface {
	ShouldContinue(ctx *WorkflowContext, iteration int) bool
}

type LoopOrchestrator struct {
	step          WorkflowStep
	condition     LoopCondition
	maxIterations int
}

func NewLoopOrchestrator(step WorkflowStep, condition LoopCondition, maxIterations int) (*LoopOrchestrator, error) {
	if maxIterations <= 0 {
		return nil, fmt.Errorf("maxIterations must be positive, got %d", maxIterations)
	}
	return &LoopOrchestrator{step: step, condition: condition, maxIterations: maxIterations}, nil
}

func (lo *LoopOrchestrator) Execute(ctx *WorkflowContext) error {
	if ctx.State.StepResults == nil {
		ctx.State.StepResults = make(map[string]StepResult)
	}
	ctx.State.Status = StepStatusRunning

	for i := 0; i < lo.maxIterations; i++ {
		if err := ctx.Err(); err != nil {
			ctx.State.Status = StepStatusFailed
			return err
		}

		step := lo.step
		step.Name = fmt.Sprintf("%s-iter-%d", lo.step.Name, i)
		if ctx.State.StepResults[step.Name].Status == StepStatusCompleted {
			continue
		}

		if !lo.condition.ShouldContinue(ctx, i) {
			ctx.State.TerminationReason = fmt.Sprintf("condition terminated at iteration %d", i)
			break
		}

		result, err := runStep(ctx, step)
		ctx.State.StepResults[step.Name] = result
		ctx.State.UpdatedAt = time.Now()
		if err != nil {
			ctx.State.Status = result.Status
			return fmt.Errorf("loop iteration %d stopped: %w", i, err)
		}
		if err := ctx.saveProgress(); err != nil {
			ctx.State.Status = StepStatusFailed
			return err
		}
	}

	if ctx.State.TerminationReason == "" {
		ctx.State.TerminationReason = fmt.Sprintf("reached max iterations (%d)", lo.maxIterations)
	}
	ctx.State.Status = StepStatusCompleted
	ctx.State.UpdatedAt = time.Now()
	return nil
}
