package workflow

import (
	"context"
	"encoding/json"
	"errors"
	"fmt"
	"testing"
	"time"
)

// funcStep adapts a function to StepExecutor.
type funcStep struct {
	name string
	run  func(ctx *WorkflowContext) (StepResult, error)
}

func (s funcStep) Name() string { return s.name }
func (s funcStep) Execute(ctx *WorkflowContext) (StepResult, error) {
	return s.run(ctx)
}

func step(name string, run func(ctx *WorkflowContext) (StepResult, error)) WorkflowStep {
	return WorkflowStep{Name: name, Executor: funcStep{name, run}}
}

func newContext(id string) *WorkflowContext {
	return &WorkflowContext{
		Context:    context.Background(),
		State:      WorkflowState{ID: id, IncidentID: "INC-1"},
		SharedData: map[string]interface{}{},
	}
}

// jsonStore keeps states as JSON, the way a database does.
type jsonStore struct {
	rows  map[string][]byte
	saves int
}

func (s *jsonStore) Save(ctx context.Context, state WorkflowState) error {
	data, err := json.Marshal(state)
	s.rows[state.ID] = data
	s.saves++
	return err
}

func (s *jsonStore) Load(ctx context.Context, id string) (WorkflowState, error) {
	var state WorkflowState
	if s.rows[id] == nil {
		return state, fmt.Errorf("workflow state not found: %s", id)
	}
	return state, json.Unmarshal(s.rows[id], &state)
}

func TestResumeContinuesAfterFailure(t *testing.T) {
	store := &jsonStore{rows: map[string][]byte{}}
	first, broken := 0, true
	orchestrator := NewSequentialOrchestrator([]WorkflowStep{
		step("first", func(ctx *WorkflowContext) (StepResult, error) {
			first++
			ctx.SharedData["found"] = "logs"
			return StepResult{Output: "ok"}, nil
		}),
		step("second", func(ctx *WorkflowContext) (StepResult, error) {
			if broken {
				return StepResult{}, errors.New("metrics are down")
			}
			return StepResult{Output: ctx.SharedData["found"]}, nil
		}),
	})

	if err := Run(store, newContext("wf-1"), orchestrator); err == nil {
		t.Fatal("expected the second step to fail")
	}
	saved, err := store.Load(context.Background(), "wf-1")
	if err != nil {
		t.Fatal(err)
	}
	if saved.Status != StepStatusFailed || saved.StepResults["second"].Reason != "metrics are down" {
		t.Errorf("failure was not saved: %+v", saved)
	}

	broken = false
	if err := NewWorkflowResumer(store).Resume(context.Background(), "wf-1", orchestrator); err != nil {
		t.Fatal(err)
	}
	saved, _ = store.Load(context.Background(), "wf-1")
	if first != 1 {
		t.Errorf("the finished step ran %d times, want 1", first)
	}
	if saved.Status != StepStatusCompleted || saved.StepResults["second"].Output != "logs" {
		t.Errorf("unexpected state after resume: %+v", saved)
	}
}

func TestProgressIsSavedWhileRunning(t *testing.T) {
	store := &jsonStore{rows: map[string][]byte{}}
	orchestrator := NewSequentialOrchestrator([]WorkflowStep{
		step("first", func(ctx *WorkflowContext) (StepResult, error) { return StepResult{}, nil }),
		step("second", func(ctx *WorkflowContext) (StepResult, error) {
			saved, err := store.Load(ctx, "wf-1")
			if err != nil || saved.StepResults["first"].Status != StepStatusCompleted {
				t.Errorf("a restart now would lose the first step: %+v, %v", saved, err)
			}
			return StepResult{}, nil
		}),
	})
	if err := Run(store, newContext("wf-1"), orchestrator); err != nil {
		t.Fatal(err)
	}
	if store.saves != 4 {
		t.Errorf("saved %d times, want before, after each step, and at the end", store.saves)
	}
}

func TestPendingStepStopsWithoutFailing(t *testing.T) {
	waiting := errors.New("waiting for a person")
	orchestrator := NewSequentialOrchestrator([]WorkflowStep{
		step("gate", func(ctx *WorkflowContext) (StepResult, error) {
			return StepResult{Status: StepStatusPending}, waiting
		}),
		step("next", func(ctx *WorkflowContext) (StepResult, error) {
			t.Error("the step after the gate ran")
			return StepResult{}, nil
		}),
	})
	wctx := newContext("wf-1")
	if err := orchestrator.Execute(wctx); !errors.Is(err, waiting) {
		t.Fatalf("got %v", err)
	}

	// Recovery plugins neither repeat a waiting step nor count it as a failure.
	asked := 0
	gate := step("gate", func(ctx *WorkflowContext) (StepResult, error) {
		asked++
		return StepResult{Status: StepStatusPending}, waiting
	})
	gate.Retryable, gate.MaxRetries = true, 3
	wrapped := NewPluginChain(
		NewRetryRecoveryPlugin(time.Millisecond, time.Millisecond),
		NewCircuitBreakerRecoveryPlugin(1, time.Hour),
	).Wrap(gate)
	for range 2 {
		result, err := wrapped.Executor.Execute(newContext("wf-1"))
		if result.Status != StepStatusPending || !errors.Is(err, waiting) {
			t.Errorf("the plugins changed a pending result: %+v, %v", result, err)
		}
	}
	if asked != 2 {
		t.Errorf("the gate was asked %d times, want 2", asked)
	}
	if wctx.State.Status != StepStatusPending || wctx.State.StepResults["gate"].Status != StepStatusPending {
		t.Errorf("unexpected state: %+v", wctx.State)
	}
}

func TestResultErrorIsAFailure(t *testing.T) {
	wctx := newContext("wf-1")
	err := NewSequentialOrchestrator([]WorkflowStep{
		step("quiet", func(ctx *WorkflowContext) (StepResult, error) {
			return StepResult{Error: errors.New("reported in the result only")}, nil
		}),
	}).Execute(wctx)
	if err == nil || wctx.State.Status != StepStatusFailed {
		t.Errorf("got %v with status %s", err, wctx.State.Status)
	}
}

func TestParallelStepsReadStateSafely(t *testing.T) {
	var steps []WorkflowStep
	for i := range 200 {
		steps = append(steps, step(fmt.Sprintf("step-%d", i), func(ctx *WorkflowContext) (StepResult, error) {
			for range ctx.State.StepResults {
			}
			ctx.SharedData["mine"] = i
			return StepResult{}, nil
		}))
	}
	wctx := newContext("wf-1")
	wctx.State.StepResults = map[string]StepResult{"earlier": {Status: StepStatusCompleted}}
	if err := Run(NewInMemoryWorkflowStore(), wctx, NewParallelOrchestrator(steps)); err != nil {
		t.Fatal(err)
	}
	if len(wctx.State.StepResults) != 201 {
		t.Errorf("got %d results, want 201", len(wctx.State.StepResults))
	}
}

func TestParallelKeepsPartialResults(t *testing.T) {
	broken := errors.New("metrics are down")
	wctx := newContext("wf-1")
	err := NewParallelOrchestrator([]WorkflowStep{
		step("logs", func(ctx *WorkflowContext) (StepResult, error) { return StepResult{Output: "lines"}, nil }),
		step("metrics", func(ctx *WorkflowContext) (StepResult, error) { return StepResult{}, broken }),
	}).Execute(wctx)
	if !errors.Is(err, broken) {
		t.Errorf("the error hides its cause: %v", err)
	}
	if wctx.State.StepResults["logs"].Output != "lines" {
		t.Errorf("the successful result was lost: %+v", wctx.State.StepResults)
	}
}

type untilDone struct{ rounds int }

func (u untilDone) ShouldContinue(ctx *WorkflowContext, iteration int) bool {
	return iteration < u.rounds
}

func TestLoopStops(t *testing.T) {
	for _, tc := range []struct{ rounds, limit, want int }{{3, 5, 3}, {9, 5, 5}} {
		runs := 0
		loop, err := NewLoopOrchestrator(step("again", func(ctx *WorkflowContext) (StepResult, error) {
			runs++
			return StepResult{}, nil
		}), untilDone{tc.rounds}, tc.limit)
		if err != nil {
			t.Fatal(err)
		}
		wctx := newContext("wf-1")
		if err := loop.Execute(wctx); err != nil {
			t.Fatal(err)
		}
		if runs != tc.want {
			t.Errorf("ran %d times, want %d (%s)", runs, tc.want, wctx.State.TerminationReason)
		}
	}
	if _, err := NewLoopOrchestrator(WorkflowStep{}, untilDone{}, 0); err == nil {
		t.Error("a loop without a limit was accepted")
	}
}

func TestStoredStateIsACopy(t *testing.T) {
	store := NewInMemoryWorkflowStore()
	wctx := newContext("wf-1")
	wctx.State.StepResults = map[string]StepResult{}
	if err := SaveProgress(store, wctx); err != nil {
		t.Fatal(err)
	}
	wctx.State.StepResults["later"] = StepResult{}
	wctx.SharedData["later"] = true
	saved, _ := store.Load(context.Background(), "wf-1")
	if len(saved.StepResults) != 0 || len(saved.SessionData) != 0 {
		t.Errorf("the stored state changed without a save: %+v", saved)
	}
}

func TestPluginsRetryAndOpenTheCircuit(t *testing.T) {
	attempts := 0
	flaky := step("flaky", func(ctx *WorkflowContext) (StepResult, error) {
		attempts++
		if attempts < 3 {
			return StepResult{}, errors.New("timeout")
		}
		return StepResult{}, nil
	})
	flaky.Retryable, flaky.MaxRetries = true, 2
	retry := NewPluginChain(NewRetryRecoveryPlugin(time.Millisecond, time.Millisecond))
	if err := NewParallelOrchestrator([]WorkflowStep{retry.Wrap(flaky)}).Execute(newContext("wf-1")); err != nil || attempts != 3 {
		t.Errorf("got %v after %d attempts", err, attempts)
	}

	attempts = 0
	down := step("down", func(ctx *WorkflowContext) (StepResult, error) {
		attempts++
		return StepResult{}, errors.New("timeout")
	})
	wrapped := NewPluginChain(NewCircuitBreakerRecoveryPlugin(2, time.Hour)).Wrap(down)
	for range 5 {
		wrapped.Executor.Execute(newContext("wf-1"))
	}
	if attempts != 2 {
		t.Errorf("the open circuit let %d calls through, want 2", attempts)
	}
}

func TestCallersWhoLeaveDoNotOpenTheCircuit(t *testing.T) {
	attempts := 0
	left := step("left", func(ctx *WorkflowContext) (StepResult, error) {
		attempts++
		return StepResult{}, fmt.Errorf("handoff: %w", context.Canceled)
	})
	wrapped := NewPluginChain(NewCircuitBreakerRecoveryPlugin(2, time.Hour)).Wrap(left)
	for range 5 {
		wrapped.Executor.Execute(newContext("wf-1"))
	}
	if attempts != 5 {
		t.Errorf("%d of 5 calls got through", attempts)
	}
}

// noFailureSoFar looks at every stored result, also at those of later rounds.
type noFailureSoFar struct{}

func (noFailureSoFar) ShouldContinue(ctx *WorkflowContext, iteration int) bool {
	for _, result := range ctx.State.StepResults {
		if result.Status == StepStatusFailed && iteration == 0 {
			return false
		}
	}
	return true
}

func TestResumedLoopRunsTheUnfinishedRound(t *testing.T) {
	runs := 0
	loop, err := NewLoopOrchestrator(step("again", func(ctx *WorkflowContext) (StepResult, error) {
		runs++
		return StepResult{}, nil
	}), noFailureSoFar{}, 2)
	if err != nil {
		t.Fatal(err)
	}
	wctx := newContext("wf-1")
	wctx.State.StepResults = map[string]StepResult{
		"again-iter-0": {Status: StepStatusCompleted},
		"again-iter-1": {Status: StepStatusFailed},
	}
	if err := loop.Execute(wctx); err != nil {
		t.Fatal(err)
	}
	if runs != 1 || wctx.State.StepResults["again-iter-1"].Status != StepStatusCompleted {
		t.Errorf("ran %d rounds, want only the unfinished one (%s)", runs, wctx.State.TerminationReason)
	}
}

// deadlineStore reports the time limit of a save.
type deadlineStore struct {
	WorkflowStore
	left time.Duration
	err  error
}

func (s *deadlineStore) Save(ctx context.Context, state WorkflowState) error {
	deadline, _ := ctx.Deadline()
	s.left, s.err = time.Until(deadline), ctx.Err()
	return nil
}

func TestSaveOutlivesTheRequestForAFewSeconds(t *testing.T) {
	ctx, cancel := context.WithCancel(context.Background())
	cancel()
	wctx := newContext("wf-1")
	wctx.Context = ctx
	store := &deadlineStore{}
	if err := SaveProgress(store, wctx); err != nil || store.err != nil {
		t.Fatalf("the save stopped with the request: %v %v", err, store.err)
	}
	if store.left <= 0 || store.left > 5*time.Second {
		t.Errorf("the save has %v, want at most 5 seconds", store.left)
	}
}
