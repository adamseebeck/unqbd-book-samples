package testutil

import (
	"context"
	"errors"
	"testing"

	"incidentops/internal/workflow"
)

// countingStep records how often it runs and what shared data it sees.
type countingStep struct {
	name        string
	runs        int
	fingerprint interface{}
}

func (s *countingStep) Name() string { return s.name }

func (s *countingStep) Execute(ctx *workflow.WorkflowContext) (workflow.StepResult, error) {
	s.runs++
	s.fingerprint = ctx.SharedData["alert_fingerprint"]
	return workflow.StepResult{Name: s.name}, nil
}

// TestWorkflowStateMachine validates persistence and status transitions.
func TestWorkflowStateMachine(t *testing.T) {
	store := NewMockWorkflowStore()
	ctx := context.Background()

	// twoSteps returns fresh steps and the Chapter 9 orchestrator that runs them.
	twoSteps := func() (*countingStep, *countingStep, workflow.Orchestrator) {
		step1, step2 := &countingStep{name: "step-1"}, &countingStep{name: "step-2"}
		return step1, step2, workflow.NewSequentialOrchestrator([]workflow.WorkflowStep{
			{Name: "step-1", Executor: step1},
			{Name: "step-2", Executor: step2},
		})
	}

	t.Run("persistence_across_steps", func(t *testing.T) {
		_, _, orchestrator := twoSteps()
		wctx := &workflow.WorkflowContext{
			Context: ctx,
			State:   workflow.WorkflowState{ID: "wf-test-1", Status: workflow.StepStatusPending},
		}

		if err := workflow.Run(store, wctx, orchestrator); err != nil {
			t.Fatalf("run failed: %v", err)
		}

		// One save before the first step, one after each step, one at the end.
		for i, want := range []int{0, 1, 2, 2} {
			if got := len(store.Saves[i].StepResults); got != want {
				t.Errorf("save %d holds %d step results, want %d", i, got, want)
			}
		}

		if got := store.Saves[3].Status; got != workflow.StepStatusCompleted {
			t.Errorf("expected completed, got %v", got)
		}
	})

	t.Run("context_cancellation", func(t *testing.T) {
		ctx, cancel := context.WithCancel(context.Background())
		cancel()

		step1, _, orchestrator := twoSteps()
		wctx := &workflow.WorkflowContext{Context: ctx, State: workflow.WorkflowState{ID: "wf-cancel"}}
		if err := workflow.Run(store, wctx, orchestrator); !errors.Is(err, context.Canceled) {
			t.Errorf("expected canceled error, got %v", err)
		}

		// No step ran, and the state is still there to resume later.
		if _, saved := store.GetState("wf-cancel"); !saved || step1.runs != 0 {
			t.Errorf("saved: %v, step-1 ran %d times", saved, step1.runs)
		}
	})

	t.Run("resumption_reconstructs_state", func(t *testing.T) {
		state := workflow.WorkflowState{
			ID:     "wf-resume",
			Status: workflow.StepStatusRunning,
			StepResults: map[string]workflow.StepResult{
				"step-1": {Name: "step-1", Status: workflow.StepStatusCompleted},
			},
			SessionData: map[string]interface{}{
				"alert_fingerprint": "abc123",
			},
		}
		if err := store.Save(ctx, state); err != nil {
			t.Fatal(err)
		}

		// step-1 finished before the crash: only step-2 may run now.
		step1, step2, orchestrator := twoSteps()
		if err := workflow.NewWorkflowResumer(store).Resume(ctx, "wf-resume", orchestrator); err != nil {
			t.Fatalf("resume failed: %v", err)
		}

		if step1.runs != 0 || step2.runs != 1 {
			t.Errorf("step-1 ran %d times, step-2 ran %d times", step1.runs, step2.runs)
		}
		if step2.fingerprint != "abc123" {
			t.Error("session data was not restored for step-2")
		}
	})
}
