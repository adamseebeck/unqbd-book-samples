package workflow

import (
	"context"
	"fmt"
	"maps"
	"sync"
	"time"
)

type WorkflowStore interface {
	Save(ctx context.Context, state WorkflowState) error
	Load(ctx context.Context, id string) (WorkflowState, error)
}

type InMemoryWorkflowStore struct {
	mu     sync.RWMutex
	states map[string]WorkflowState
}

func NewInMemoryWorkflowStore() *InMemoryWorkflowStore {
	return &InMemoryWorkflowStore{
		states: make(map[string]WorkflowState),
	}
}

func (s *InMemoryWorkflowStore) Save(ctx context.Context, state WorkflowState) error {
	select {
	case <-ctx.Done():
		return ctx.Err()
	default:
	}
	s.mu.Lock()
	defer s.mu.Unlock()
	state.UpdatedAt = time.Now()
	s.states[state.ID] = copyState(state)
	return nil
}

func (s *InMemoryWorkflowStore) Load(ctx context.Context, id string) (WorkflowState, error) {
	select {
	case <-ctx.Done():
		return WorkflowState{}, ctx.Err()
	default:
	}
	s.mu.RLock()
	defer s.mu.RUnlock()
	state, ok := s.states[id]
	if !ok {
		return WorkflowState{}, fmt.Errorf("workflow state not found: %s", id)
	}
	return copyState(state), nil
}

// copyState keeps a running workflow and the stored one from sharing maps.
func copyState(state WorkflowState) WorkflowState {
	state.StepResults = maps.Clone(state.StepResults)
	state.SessionData = maps.Clone(state.SessionData)
	return state
}

type WorkflowResumer struct {
	store WorkflowStore
}

func NewWorkflowResumer(store WorkflowStore) *WorkflowResumer {
	return &WorkflowResumer{store: store}
}

func (wr *WorkflowResumer) Resume(ctx context.Context, workflowID string, orchestrator Orchestrator) error {
	state, err := wr.store.Load(ctx, workflowID)
	if err != nil {
		return err
	}

	sharedData := make(map[string]interface{})
	if state.SessionData != nil {
		for k, v := range state.SessionData {
			sharedData[k] = v
		}
	}

	wctx := &WorkflowContext{
		Context:    ctx,
		State:      state,
		IncidentID: state.IncidentID,
		SessionID:  state.ID,
		SharedData: sharedData,
	}

	return Run(wr.store, wctx, orchestrator)
}

// Run executes a workflow and saves it before the first step, after every step,
// and at the end, whether or not it succeeded.
func Run(store WorkflowStore, wctx *WorkflowContext, orchestrator Orchestrator) error {
	wctx.Store = store
	if err := wctx.saveProgress(); err != nil {
		return err
	}
	runErr := orchestrator.Execute(wctx)
	if err := wctx.saveProgress(); err != nil {
		return err
	}
	return runErr
}

// SaveProgress persists the workflow, including the data steps shared. It still
// saves when the request was canceled.
func SaveProgress(store WorkflowStore, wctx *WorkflowContext) error {
	wctx.State.SessionData = wctx.SharedData
	ctx, cancel := context.WithTimeout(context.WithoutCancel(wctx), 5*time.Second)
	defer cancel()
	if err := store.Save(ctx, wctx.State); err != nil {
		return fmt.Errorf("saving workflow %s: %w", wctx.State.ID, err)
	}
	return nil
}

func (wctx *WorkflowContext) saveProgress() error {
	if wctx.Store == nil {
		return nil
	}
	return SaveProgress(wctx.Store, wctx)
}
