package approval

import (
	"context"
	"database/sql"
	"encoding/json"
	"errors"
	"fmt"
	"net/http"
	"net/http/httptest"
	"strings"
	"sync"
	"testing"
	"time"

	"incidentops/internal/config"
	"incidentops/internal/domain"
	"incidentops/internal/workflow"
)

// memoryStore follows the ApprovalStore contract without a database.
type memoryStore struct {
	mu       sync.Mutex
	requests map[string]domain.ApprovalRequest
	auditErr error // makes every change fail, as a failed audit write does
}

func newMemoryStore() *memoryStore {
	return &memoryStore{requests: map[string]domain.ApprovalRequest{}}
}

func (s *memoryStore) Create(ctx context.Context, req domain.ApprovalRequest) error {
	s.mu.Lock()
	defer s.mu.Unlock()
	if s.auditErr != nil {
		return s.auditErr
	}
	s.requests[req.ID] = req
	return nil
}

func (s *memoryStore) Update(ctx context.Context, req domain.ApprovalRequest) error {
	s.mu.Lock()
	defer s.mu.Unlock()
	if s.requests[req.ID].Status != domain.ApprovalStatusPending {
		return ErrAlreadyResolved
	}
	if s.auditErr != nil {
		return s.auditErr
	}
	s.requests[req.ID] = req
	return nil
}

func (s *memoryStore) find(match func(domain.ApprovalRequest) bool) (domain.ApprovalRequest, error) {
	s.mu.Lock()
	defer s.mu.Unlock()
	for _, req := range s.requests {
		if match(req) {
			return req, nil
		}
	}
	return domain.ApprovalRequest{}, sql.ErrNoRows
}

func (s *memoryStore) GetByID(ctx context.Context, id string) (domain.ApprovalRequest, error) {
	return s.find(func(r domain.ApprovalRequest) bool { return r.ID == id })
}

func (s *memoryStore) GetByWorkflow(ctx context.Context, workflowID string) (domain.ApprovalRequest, error) {
	return s.find(func(r domain.ApprovalRequest) bool {
		return r.WorkflowID == workflowID && r.Status == domain.ApprovalStatusPending
	})
}

func (s *memoryStore) GetByStep(ctx context.Context, workflowID, stepName string) (domain.ApprovalRequest, error) {
	return s.find(func(r domain.ApprovalRequest) bool { return r.WorkflowID == workflowID && r.StepName == stepName })
}

func (s *memoryStore) ListPending(ctx context.Context) ([]domain.ApprovalRequest, error) {
	pending := []domain.ApprovalRequest{}
	s.mu.Lock()
	defer s.mu.Unlock()
	for _, req := range s.requests {
		if req.Status == domain.ApprovalStatusPending {
			pending = append(pending, req)
		}
	}
	return pending, nil
}

type memoryAudit struct {
	mu     sync.Mutex
	events []domain.AuditEvent
}

func (a *memoryAudit) LogDecision(ctx context.Context, event domain.AuditEvent) error {
	a.mu.Lock()
	defer a.mu.Unlock()
	a.events = append(a.events, event)
	return nil
}

func (a *memoryAudit) LogApproval(ctx context.Context, req domain.ApprovalRequest, action string) error {
	return nil
}

// countedStep is the dangerous action; it counts how often it ran.
type countedStep struct {
	name string
	mu   sync.Mutex
	runs int
}

func (s *countedStep) Name() string { return s.name }

func (s *countedStep) Execute(ctx *workflow.WorkflowContext) (workflow.StepResult, error) {
	s.mu.Lock()
	defer s.mu.Unlock()
	s.runs++
	return workflow.StepResult{Output: s.name}, nil
}

// Tokens for these tests only.
var (
	aliceToken = strings.Repeat("a", 32)
	bobToken   = strings.Repeat("b", 32)
	carolToken = strings.Repeat("c", 32)
)

// gate is a paused workflow with one confirmation gate, and the HTTP handler for it.
type gate struct {
	store     *memoryStore
	audit     *memoryAudit
	workflows *workflow.InMemoryWorkflowStore
	action    *countedStep
	after     *countedStep
	handler   http.Handler
	id        string
}

func newGate(t *testing.T, timeout time.Duration) *gate {
	t.Helper()
	g := &gate{
		store:     newMemoryStore(),
		audit:     &memoryAudit{},
		workflows: workflow.NewInMemoryWorkflowStore(),
		action:    &countedStep{name: "rollback"},
		after:     &countedStep{name: "notify"},
	}
	policy := &config.ApprovalConfig{Rules: []config.ConfirmationRule{
		{ActionType: "rollback", RequireApproval: true, Timeout: timeout, Approvers: []string{"alice", "bob"}},
	}}
	operators, err := LoadOperatorTokens("alice:" + aliceToken + ", bob:" + bobToken + ",carol:" + carolToken)
	if err != nil {
		t.Fatal(err)
	}
	build := func(domain.ApprovalRequest) (workflow.Orchestrator, error) {
		return workflow.NewSequentialOrchestrator([]workflow.WorkflowStep{
			{Name: "rollback", Executor: NewConfirmableStep(g.action, domain.ActionTypeRollback, g.store, policy.RuleFor("rollback"))},
			{Name: "notify", Executor: g.after},
		}), nil
	}
	g.handler = NewHTTPApprovalHandler(g.store, g.audit, NewStoreConfirmationHandler(g.store),
		workflow.NewWorkflowResumer(g.workflows), build, operators, policy)

	orchestrator, _ := build(domain.ApprovalRequest{})
	err = workflow.Run(g.workflows, &workflow.WorkflowContext{
		Context:    context.Background(),
		IncidentID: "INC-1",
		SharedData: map[string]interface{}{"service_name": "checkout"},
		State:      workflow.WorkflowState{ID: "wf-1", IncidentID: "INC-1"},
	}, orchestrator)
	if !errors.Is(err, ErrApprovalPending) {
		t.Fatalf("the workflow did not wait: %v", err)
	}
	req, err := g.store.GetByStep(context.Background(), "wf-1", "rollback")
	if err != nil {
		t.Fatal(err)
	}
	g.id = req.ID
	return g
}

func (g *gate) decide(token, body string) *httptest.ResponseRecorder {
	r := httptest.NewRequest(http.MethodPost, "/api/v1/approvals/resolve", strings.NewReader(body))
	if token != "" {
		r.Header.Set("Authorization", "Bearer "+token)
	}
	w := httptest.NewRecorder()
	g.handler.ServeHTTP(w, r)
	return w
}

func (g *gate) body(approved bool) string {
	return fmt.Sprintf(`{"approval_id":%q,"approved":%t,"rationale":"checked the dashboard"}`, g.id, approved)
}

func (g *gate) expect(t *testing.T, runs int, status workflow.StepStatus) {
	t.Helper()
	state, err := g.workflows.Load(context.Background(), "wf-1")
	if err != nil {
		t.Fatal(err)
	}
	if g.action.runs != runs || g.after.runs != runs || state.Status != status {
		t.Errorf("action ran %d times, next step %d times, workflow is %s; want %d, %d, %s",
			g.action.runs, g.after.runs, state.Status, runs, runs, status)
	}
}

func TestPendingStopsAndApprovalContinues(t *testing.T) {
	g := newGate(t, time.Hour)
	g.expect(t, 0, workflow.StepStatusPending)

	w := g.decide(aliceToken, g.body(true))
	if w.Code != http.StatusOK {
		t.Fatalf("got %d: %s", w.Code, w.Body)
	}
	g.expect(t, 1, workflow.StepStatusCompleted)

	// A second decision, whatever it says, returns the first one and runs nothing.
	w = g.decide(bobToken, g.body(false))
	var original domain.ApprovalRequest
	if err := json.Unmarshal(w.Body.Bytes(), &original); err != nil {
		t.Fatal(err)
	}
	if original.Status != domain.ApprovalStatusApproved || original.ApprovedBy != "alice" {
		t.Errorf("the decision changed: %+v", original)
	}
	g.expect(t, 1, workflow.StepStatusCompleted)
}

func TestDenialStopsTheWorkflow(t *testing.T) {
	g := newGate(t, time.Hour)
	if w := g.decide(aliceToken, g.body(false)); w.Code != http.StatusOK {
		t.Fatalf("got %d: %s", w.Code, w.Body)
	}
	g.expect(t, 0, workflow.StepStatusFailed)
	g.decide(bobToken, g.body(true))
	g.expect(t, 0, workflow.StepStatusFailed)
}

func TestOperatorsAtTheSameMomentRunTheActionOnce(t *testing.T) {
	g := newGate(t, time.Hour)
	var wg sync.WaitGroup
	for i := range 40 {
		token := []string{aliceToken, bobToken}[i%2]
		wg.Go(func() {
			if w := g.decide(token, g.body(true)); w.Code != http.StatusOK {
				t.Errorf("got %d: %s", w.Code, w.Body)
			}
		})
	}
	wg.Wait()
	g.expect(t, 1, workflow.StepStatusCompleted)
}

func TestExpiredRequestCannotBeApproved(t *testing.T) {
	g := newGate(t, time.Nanosecond)
	time.Sleep(5 * time.Millisecond)
	if w := g.decide(aliceToken, g.body(true)); w.Code != http.StatusConflict {
		t.Errorf("got %d: %s", w.Code, w.Body)
	}
	g.expect(t, 0, workflow.StepStatusPending)
	stored, _ := g.store.GetByID(context.Background(), g.id)
	if stored.Status != domain.ApprovalStatusExpired || stored.ApprovedBy != "" {
		t.Errorf("unexpected request: %+v", stored)
	}
}

func TestOnlyApproversDecide(t *testing.T) {
	g := newGate(t, time.Hour)
	named := strings.Replace(g.body(true), "{", `{"actor":"alice","approved_by":"alice",`, 1)
	for name, tc := range map[string]struct {
		token string
		want  int
	}{
		"no token":     {"", http.StatusUnauthorized},
		"wrong token":  {strings.Repeat("x", 32), http.StatusUnauthorized},
		"part of one":  {aliceToken[:31], http.StatusUnauthorized},
		"the name":     {"alice", http.StatusUnauthorized},
		"not approver": {carolToken, http.StatusForbidden},
	} {
		if w := g.decide(tc.token, named); w.Code != tc.want {
			t.Errorf("%s: got %d, want %d", name, w.Code, tc.want)
		}
	}
	g.expect(t, 0, workflow.StepStatusPending)
	if len(g.audit.events) != 1 || g.audit.events[0].Actor != "carol" || g.audit.events[0].Outcome != "refused" {
		t.Errorf("the refused decision was not recorded: %+v", g.audit.events)
	}

	// The name on record is the signed-in operator, not the one in the body.
	g.decide(bobToken, named)
	stored, _ := g.store.GetByID(context.Background(), g.id)
	if stored.ApprovedBy != "bob" {
		t.Errorf("recorded %q as the operator, want bob", stored.ApprovedBy)
	}
}

func TestListRequiresSignIn(t *testing.T) {
	g := newGate(t, time.Hour)
	w := httptest.NewRecorder()
	g.handler.ServeHTTP(w, httptest.NewRequest(http.MethodGet, "/api/v1/approvals/pending", nil))
	if w.Code != http.StatusUnauthorized || strings.Contains(w.Body.String(), "checkout") {
		t.Errorf("got %d: %s", w.Code, w.Body)
	}
}

func TestIncompleteDecisionIsRefused(t *testing.T) {
	g := newGate(t, time.Hour)
	for _, body := range []string{
		"", "{", `{"approved":true}`,
		fmt.Sprintf(`{"approval_id":%q,"rationale":"no decision"}`, g.id),
		fmt.Sprintf(`{"approval_id":%q,"approved":true,"rationale":"  "}`, g.id),
		fmt.Sprintf(`{"approval_id":%q,"approved":true,"rationale":%q}`, g.id, strings.Repeat("x", 5000)),
	} {
		if w := g.decide(aliceToken, body); w.Code != http.StatusBadRequest {
			t.Errorf("%.60s: got %d", body, w.Code)
		}
	}
	g.expect(t, 0, workflow.StepStatusPending)
}

func TestFailedAuditStopsTheAction(t *testing.T) {
	g := newGate(t, time.Hour)
	g.store.auditErr = errors.New("audit table is full of secrets")
	w := g.decide(aliceToken, g.body(true))
	if w.Code != http.StatusInternalServerError || strings.Contains(w.Body.String(), "secrets") {
		t.Errorf("got %d: %s", w.Code, w.Body)
	}
	g.expect(t, 0, workflow.StepStatusPending)

	// The request is still open, so the operator can decide once auditing works.
	g.store.auditErr = nil
	g.decide(aliceToken, g.body(true))
	g.expect(t, 1, workflow.StepStatusCompleted)
}

func TestApprovalBelongsToOneAction(t *testing.T) {
	ctx := context.Background()
	store := newMemoryStore()
	ask := func(action domain.ActionType, workflowID, step string) error {
		_, err := RequireConfirmation(ctx, store, action, workflowID, step, "INC-1", "checkout", "needed", time.Hour)
		return err
	}
	if err := ask(domain.ActionTypePage, "wf-1", "act"); !errors.Is(err, ErrApprovalPending) {
		t.Fatal(err)
	}
	req, _ := store.GetByStep(ctx, "wf-1", "act")
	req.Status = domain.ApprovalStatusApproved
	if err := store.Update(ctx, req); err != nil {
		t.Fatal(err)
	}

	if err := ask(domain.ActionTypePage, "wf-1", "act"); err != nil {
		t.Errorf("the approved action was refused: %v", err)
	}
	if err := ask(domain.ActionTypeDatabaseMigration, "wf-1", "act"); err == nil || errors.Is(err, ErrApprovalPending) {
		t.Errorf("a page approval was accepted for a migration: %v", err)
	}
	if err := ask(domain.ActionTypePage, "wf-1", "other"); !errors.Is(err, ErrApprovalPending) {
		t.Errorf("another step was opened: %v", err)
	}
	if err := ask(domain.ActionTypePage, "wf-2", "act"); !errors.Is(err, ErrApprovalPending) {
		t.Errorf("another workflow was opened: %v", err)
	}

	if _, err := RequireConfirmation(ctx, store, domain.ActionTypePage, "wf-1", "act", "INC-1", "billing", "needed", time.Hour); err == nil || errors.Is(err, ErrApprovalPending) {
		t.Errorf("an approval for checkout was accepted for billing: %v", err)
	}

	req.ID, req.StepName, req.ExpiresAt = "apr-late", "late", time.Now().Add(-time.Second)
	store.requests[req.ID] = req
	if err := ask(domain.ActionTypePage, "wf-1", "late"); !errors.Is(err, ErrApprovalExpired) {
		t.Errorf("an expired approval opened the gate: %v", err)
	}
	req.ID, req.StepName, req.ExpiresAt, req.Status = "apr-odd", "odd", time.Now().Add(time.Hour), "maybe"
	store.requests[req.ID] = req
	if err := ask(domain.ActionTypePage, "wf-1", "odd"); err == nil {
		t.Error("an unknown status opened the gate")
	}
}

func TestOperatorTokensHaveNoDefault(t *testing.T) {
	long := strings.Repeat("t", 32)
	for _, setting := range []string{
		"", " ", ",", "alice", "alice:", ":" + long, "alice:short", "alice:" + long + ",", "alice:" + long + ",bob:" + long,
	} {
		if tokens, err := LoadOperatorTokens(setting); err == nil {
			t.Errorf("%q was accepted with %d operators", setting, len(tokens))
		} else if strings.Contains(err.Error(), long) {
			t.Errorf("the error repeats the token: %v", err)
		}
	}
	r := httptest.NewRequest(http.MethodGet, "/", nil)
	r.Header.Set("Authorization", "Bearer ")
	if name, ok := (OperatorTokens{}).Identify(r); ok {
		t.Errorf("an empty table signed in %q", name)
	}
}

// Two gated steps may share an executor name; one approval must release only one of them.
func TestOneApprovalReleasesOneStep(t *testing.T) {
	store := newMemoryStore()
	first, second := &countedStep{name: "rollback"}, &countedStep{name: "rollback"}
	rule := config.ConfirmationRule{ActionType: "rollback", RequireApproval: true, Timeout: time.Hour}
	orchestrator := workflow.NewSequentialOrchestrator([]workflow.WorkflowStep{
		{Name: "rollback_api", Executor: NewConfirmableStep(first, domain.ActionTypeRollback, store, rule)},
		{Name: "rollback_db", Executor: NewConfirmableStep(second, domain.ActionTypeRollback, store, rule)},
	})
	workflows := workflow.NewInMemoryWorkflowStore()
	err := workflow.Run(workflows, &workflow.WorkflowContext{
		Context:    context.Background(),
		IncidentID: "INC-2",
		SharedData: map[string]interface{}{"service_name": "checkout"},
		State:      workflow.WorkflowState{ID: "wf-2", IncidentID: "INC-2"},
	}, orchestrator)
	if !errors.Is(err, ErrApprovalPending) {
		t.Fatalf("the first step did not wait: %v", err)
	}

	req, err := store.GetByStep(context.Background(), "wf-2", "rollback_api")
	if err != nil {
		t.Fatal(err)
	}
	req.Status, req.ApprovedBy = domain.ApprovalStatusApproved, "alice"
	if err := store.Update(context.Background(), req); err != nil {
		t.Fatal(err)
	}
	err = workflow.NewWorkflowResumer(workflows).Resume(context.Background(), "wf-2", orchestrator)
	if !errors.Is(err, ErrApprovalPending) {
		t.Fatalf("the second step did not wait: %v", err)
	}
	if first.runs != 1 || second.runs != 0 {
		t.Errorf("the steps ran %d and %d times, want 1 and 0", first.runs, second.runs)
	}
}

func TestPluginChainAsksForEveryStep(t *testing.T) {
	store := newMemoryStore()
	first, second := &countedStep{name: "rollback"}, &countedStep{name: "rollback"}
	rule := config.ConfirmationRule{ActionType: "rollback", RequireApproval: true, Timeout: time.Hour}
	wctx := &workflow.WorkflowContext{
		Context:    context.Background(),
		IncidentID: "INC-3",
		SharedData: map[string]interface{}{"service_name": "checkout"},
		State:      workflow.WorkflowState{ID: "wf-3", IncidentID: "INC-3"},
	}
	chain := workflow.NewPluginChain()
	chain.Execute(wctx, workflow.WorkflowStep{Name: "rollback_api", Executor: NewConfirmableStep(first, domain.ActionTypeRollback, store, rule)})
	req, err := store.GetByStep(context.Background(), "wf-3", "rollback_api")
	if err != nil {
		t.Fatal(err)
	}
	req.Status, req.ApprovedBy = domain.ApprovalStatusApproved, "alice"
	if err := store.Update(context.Background(), req); err != nil {
		t.Fatal(err)
	}
	_, err = chain.Execute(wctx, workflow.WorkflowStep{Name: "rollback_db", Executor: NewConfirmableStep(second, domain.ActionTypeRollback, store, rule)})
	if !errors.Is(err, ErrApprovalPending) || second.runs != 0 {
		t.Errorf("the second step ran %d times without its own approval: %v", second.runs, err)
	}
}
