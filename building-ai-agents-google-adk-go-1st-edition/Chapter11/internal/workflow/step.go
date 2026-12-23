package workflow

import "time"

type StepExecutor interface {
	Execute(ctx *WorkflowContext) (StepResult, error)
	Name() string
}

type WorkflowStep struct {
	Name       string
	Executor   StepExecutor
	DependsOn  []string
	Retryable  bool
	MaxRetries int
}

type Orchestrator interface {
	Execute(ctx *WorkflowContext) error
}

// runStep executes one step and settles its outcome the same way for every
// orchestrator. A step that is waiting stays pending; any other error is a failure.
func runStep(ctx *WorkflowContext, step WorkflowStep) (StepResult, error) {
	ctx.StepName = step.Name
	start := time.Now()
	result, err := step.Executor.Execute(ctx)
	result.Duration = time.Since(start)
	result.Name = step.Name

	if err == nil {
		err = result.Error
	}
	if err == nil {
		result.Status = StepStatusCompleted
		return result, nil
	}
	if result.Status != StepStatusPending {
		result.Status = StepStatusFailed
	}
	result.Error = err
	result.Reason = err.Error()
	return result, err
}
