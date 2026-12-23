package workflow

import (
	"fmt"
	"time"
)

type SequentialOrchestrator struct {
	steps []WorkflowStep
}

func NewSequentialOrchestrator(steps []WorkflowStep) *SequentialOrchestrator {
	return &SequentialOrchestrator{steps: steps}
}

func (so *SequentialOrchestrator) Execute(ctx *WorkflowContext) error {
	if ctx.State.StepResults == nil {
		ctx.State.StepResults = make(map[string]StepResult)
	}
	ctx.State.Status = StepStatusRunning

	for _, step := range so.steps {
		if err := ctx.Err(); err != nil {
			ctx.State.Status = StepStatusFailed
			return err
		}

		// A resumed workflow continues after the steps it already finished.
		if ctx.State.StepResults[step.Name].Status == StepStatusCompleted {
			continue
		}

		result, err := runStep(ctx, step)
		ctx.State.StepResults[step.Name] = result
		ctx.State.UpdatedAt = time.Now()
		if err != nil {
			ctx.State.Status = result.Status
			return fmt.Errorf("step %s stopped: %w", step.Name, err)
		}
		if err := ctx.saveProgress(); err != nil {
			ctx.State.Status = StepStatusFailed
			return err
		}
	}

	ctx.State.Status = StepStatusCompleted
	ctx.State.UpdatedAt = time.Now()
	return nil
}
