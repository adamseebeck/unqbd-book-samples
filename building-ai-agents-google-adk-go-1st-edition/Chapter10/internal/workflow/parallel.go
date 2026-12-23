package workflow

import (
	"errors"
	"fmt"
	"maps"
	"sync"
	"time"

	"golang.org/x/sync/errgroup"
)

type ParallelOrchestrator struct {
	steps []WorkflowStep
}

func NewParallelOrchestrator(steps []WorkflowStep) *ParallelOrchestrator {
	return &ParallelOrchestrator{steps: steps}
}

func (po *ParallelOrchestrator) Execute(ctx *WorkflowContext) error {
	if ctx.State.StepResults == nil {
		ctx.State.StepResults = make(map[string]StepResult)
	}
	ctx.State.Status = StepStatusRunning

	var mu sync.Mutex
	g, ctxCtx := errgroup.WithContext(ctx)
	var partialErrors []error

	// Steps read a copy of the state, because results are written while they run.
	state := ctx.State
	completed := maps.Clone(ctx.State.StepResults)

	for _, step := range po.steps {
		if completed[step.Name].Status == StepStatusCompleted {
			continue
		}
		stepCtx := &WorkflowContext{
			Context:    ctxCtx,
			State:      state,
			IncidentID: ctx.IncidentID,
			SessionID:  ctx.SessionID,
			SharedData: make(map[string]interface{}),
		}
		stepCtx.State.StepResults = maps.Clone(completed)

		g.Go(func() error {
			result, err := runStep(stepCtx, step)

			mu.Lock()
			defer mu.Unlock()
			ctx.State.StepResults[step.Name] = result
			ctx.State.UpdatedAt = time.Now()
			if err == nil {
				err = ctx.saveProgress()
			}
			if err != nil {
				partialErrors = append(partialErrors, fmt.Errorf("step %s failed: %w", step.Name, err))
			}
			return nil
		})
	}

	if err := g.Wait(); err != nil {
		ctx.State.Status = StepStatusFailed
		return err
	}

	if len(partialErrors) > 0 {
		ctx.State.Status = StepStatusFailed
		return fmt.Errorf("parallel execution had %d partial failures: %w", len(partialErrors), errors.Join(partialErrors...))
	}

	ctx.State.Status = StepStatusCompleted
	ctx.State.UpdatedAt = time.Now()
	return nil
}
