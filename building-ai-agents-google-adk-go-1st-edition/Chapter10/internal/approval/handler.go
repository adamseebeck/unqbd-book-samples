package approval

import (
	"context"
	"database/sql"
	"encoding/json"
	"errors"
	"log"
	"net/http"
	"slices"
	"strings"
	"time"

	"go.opentelemetry.io/otel"
	"go.opentelemetry.io/otel/attribute"
	"go.opentelemetry.io/otel/trace"
	"incidentops/internal/config"
	"incidentops/internal/domain"
	"incidentops/internal/workflow"
)

// OrchestratorFactory creates an orchestrator for resuming a specific workflow instance.
type OrchestratorFactory func(approval domain.ApprovalRequest) (workflow.Orchestrator, error)

// HTTPApprovalHandler exposes REST endpoints for human operators.
type HTTPApprovalHandler struct {
	store     ApprovalStore
	logger    AuditLogger
	handler   ConfirmationHandler
	resumer   *workflow.WorkflowResumer
	factory   OrchestratorFactory
	operators OperatorTokens
	policy    *config.ApprovalConfig
}

func NewHTTPApprovalHandler(store ApprovalStore, logger AuditLogger, handler ConfirmationHandler, resumer *workflow.WorkflowResumer, factory OrchestratorFactory, operators OperatorTokens, policy *config.ApprovalConfig) *HTTPApprovalHandler {
	return &HTTPApprovalHandler{
		store:     store,
		logger:    logger,
		handler:   handler,
		resumer:   resumer,
		factory:   factory,
		operators: operators,
		policy:    policy,
	}
}

func (h *HTTPApprovalHandler) ServeHTTP(w http.ResponseWriter, r *http.Request) {
	actor, ok := h.operators.Identify(r)
	if !ok {
		http.Error(w, "unauthorized", http.StatusUnauthorized)
		return
	}

	switch r.Method + " " + r.URL.Path {
	case "GET /api/v1/approvals/pending":
		h.listPending(w, r)
	case "POST /api/v1/approvals/resolve":
		h.resolve(w, r, actor)
	default:
		http.NotFound(w, r)
	}
}

func (h *HTTPApprovalHandler) listPending(w http.ResponseWriter, r *http.Request) {
	pending, err := h.store.ListPending(r.Context())
	if err != nil {
		serverError(w, "could not list approvals", err)
		return
	}
	writeJSON(w, pending)
}

func (h *HTTPApprovalHandler) resolve(w http.ResponseWriter, r *http.Request, actor string) {
	// The operator's name comes from the sign-in, never from the body.
	var req struct {
		ApprovalID string `json:"approval_id"`
		Approved   *bool  `json:"approved"`
		Rationale  string `json:"rationale"`
	}
	err := json.NewDecoder(http.MaxBytesReader(w, r.Body, 4096)).Decode(&req)
	if err != nil || req.Approved == nil || strings.TrimSpace(req.Rationale) == "" {
		http.Error(w, "approval_id, approved, and rationale are required", http.StatusBadRequest)
		return
	}

	requested, err := h.store.GetByID(r.Context(), req.ApprovalID)
	if errors.Is(err, sql.ErrNoRows) {
		http.Error(w, "approval not found", http.StatusNotFound)
		return
	}
	if err != nil {
		serverError(w, "could not load the approval", err)
		return
	}
	if !slices.Contains(h.policy.RuleFor(string(requested.ActionType)).Approvers, actor) {
		event := domain.AuditEvent{Timestamp: time.Now().UTC(), Type: "access", Actor: actor, Action: "resolve",
			Resource: requested.ID, Outcome: "refused", TraceID: requested.TraceID}
		if err := h.logger.LogDecision(r.Context(), event); err != nil {
			log.Printf("refused decision by %s was not recorded: %v", actor, err)
		}
		http.Error(w, "not an approver for this action", http.StatusForbidden)
		return
	}

	// Rebuild the workflow first, so a decision is never stored for an action nobody can run.
	orch, err := h.factory(requested)
	if err != nil {
		serverError(w, "no workflow for this approval", err)
		return
	}

	approval, err := h.handler.Resolve(r.Context(), requested.ID, *req.Approved, actor, req.Rationale)
	switch {
	case errors.Is(err, ErrAlreadyResolved) && approval.Status != domain.ApprovalStatusExpired:
		// A repeated decision returns the original result and runs nothing.
		writeJSON(w, approval)
		return
	case errors.Is(err, ErrApprovalExpired), errors.Is(err, ErrAlreadyResolved):
		http.Error(w, "approval expired", http.StatusConflict)
		return
	case err != nil:
		serverError(w, "the decision was not stored", err)
		return
	}

	// A rollback must not stop halfway because the operator closed the browser.
	if err := h.resume(context.WithoutCancel(r.Context()), approval, orch); err != nil {
		serverError(w, "the decision is stored, but the workflow failed", err)
		return
	}
	writeJSON(w, approval)
}

// resume runs the saved workflow in a new span linked to the one that paused.
// After a denial the gate stops the workflow and marks it as failed.
func (h *HTTPApprovalHandler) resume(ctx context.Context, approval *domain.ApprovalRequest, orch workflow.Orchestrator) error {
	traceID, _ := trace.TraceIDFromHex(approval.TraceID)
	spanID, _ := trace.SpanIDFromHex(approval.SpanID)
	link := trace.Link{
		SpanContext: trace.NewSpanContext(trace.SpanContextConfig{
			TraceID:    traceID,
			SpanID:     spanID,
			TraceFlags: trace.FlagsSampled,
		}),
	}
	ctx, span := otel.Tracer("incidentops").Start(ctx, "WorkflowResumption",
		trace.WithLinks(link),
		trace.WithAttributes(attribute.String("workflow.id", approval.WorkflowID)),
	)
	defer span.End()

	err := h.resumer.Resume(ctx, approval.WorkflowID, orch)
	if errors.Is(err, ErrApprovalPending) || errors.Is(err, ErrApprovalDenied) {
		return nil // waiting at the next gate, or closed by the denial
	}
	if err != nil {
		span.RecordError(err)
	}
	return err
}

func writeJSON(w http.ResponseWriter, value any) {
	w.Header().Set("Content-Type", "application/json")
	if err := json.NewEncoder(w).Encode(value); err != nil {
		log.Printf("writing response: %v", err)
	}
}

// serverError logs the cause and keeps it out of the response.
func serverError(w http.ResponseWriter, message string, err error) {
	log.Printf("%s: %v", message, err)
	http.Error(w, message, http.StatusInternalServerError)
}
