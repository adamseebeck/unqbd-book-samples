package controller

import (
	"context"
	"crypto/rand"
	"database/sql"
	"encoding/json"
	"errors"
	"fmt"
	"log"
	"net/http"
	"time"

	"incidentops/internal/approval"
	"incidentops/internal/config"
	"incidentops/internal/domain"
	"incidentops/internal/workflow"
)

// ApprovalController runs workflows that stop at a confirmation gate.
type ApprovalController struct {
	approvals approval.ApprovalStore
	workflows workflow.WorkflowStore
	logger    approval.AuditLogger
	operators approval.OperatorTokens
	policy    *config.ApprovalConfig
}

// NewApprovalController keeps requests, workflows, and audit events in one database.
func NewApprovalController(db *sql.DB, operators approval.OperatorTokens, policy *config.ApprovalConfig) *ApprovalController {
	return &ApprovalController{
		approvals: approval.NewPostgresApprovalStore(db),
		workflows: workflow.NewPostgresWorkflowStore(db),
		logger:    approval.NewSAIFAuditLogger(db),
		operators: operators,
		policy:    policy,
	}
}

// StartRollback runs the workflow up to the confirmation gate and saves it.
// It returns approval.ErrApprovalPending while the workflow waits.
func (c *ApprovalController) StartRollback(ctx context.Context, incidentID, serviceName string) (string, error) {
	workflowID := "rollback-" + rand.Text()
	wctx := &workflow.WorkflowContext{
		Context:    ctx,
		IncidentID: incidentID,
		SharedData: map[string]interface{}{"service_name": serviceName},
		State: workflow.WorkflowState{
			ID:         workflowID,
			IncidentID: incidentID,
			Status:     workflow.StepStatusPending,
			CreatedAt:  time.Now().UTC(),
		},
	}
	return workflowID, workflow.Run(c.workflows, wctx, c.rollbackWorkflow(incidentID, serviceName))
}

func (c *ApprovalController) rollbackWorkflow(incidentID, serviceName string) workflow.Orchestrator {
	step := &rollbackExecutionStep{incidentID: incidentID, serviceName: serviceName}
	rule := c.policy.RuleFor(string(domain.ActionTypeRollback))
	return workflow.NewSequentialOrchestrator([]workflow.WorkflowStep{{
		Name:     step.Name(),
		Executor: approval.NewConfirmableStep(step, domain.ActionTypeRollback, c.approvals, rule),
	}})
}

// workflowFor rebuilds the steps of the workflow an approval belongs to.
func (c *ApprovalController) workflowFor(req domain.ApprovalRequest) (workflow.Orchestrator, error) {
	if req.ActionType != domain.ActionTypeRollback {
		return nil, fmt.Errorf("no workflow registered for action %q", req.ActionType)
	}
	return c.rollbackWorkflow(req.IncidentID, req.ServiceName), nil
}

// RegisterRoutes adds the operator endpoints.
func (c *ApprovalController) RegisterRoutes(mux *http.ServeMux) {
	mux.HandleFunc("POST /api/v1/rollbacks", c.handleRollback)
	mux.Handle("/api/v1/approvals/", approval.NewHTTPApprovalHandler(
		c.approvals,
		c.logger,
		approval.NewStoreConfirmationHandler(c.approvals),
		workflow.NewWorkflowResumer(c.workflows),
		c.workflowFor,
		c.operators,
		c.policy,
	))
}

func (c *ApprovalController) handleRollback(w http.ResponseWriter, r *http.Request) {
	operator, ok := c.operators.Identify(r)
	if !ok {
		http.Error(w, "unauthorized", http.StatusUnauthorized)
		return
	}
	var req struct {
		IncidentID  string `json:"incident_id"`
		ServiceName string `json:"service_name"`
	}
	err := json.NewDecoder(http.MaxBytesReader(w, r.Body, 4096)).Decode(&req)
	if err != nil || req.IncidentID == "" || req.ServiceName == "" {
		http.Error(w, "incident_id and service_name are required", http.StatusBadRequest)
		return
	}

	workflowID, err := c.StartRollback(r.Context(), req.IncidentID, req.ServiceName)
	status := workflow.StepStatusCompleted
	if errors.Is(err, approval.ErrApprovalPending) {
		status = workflow.StepStatusPending
	} else if err != nil {
		log.Printf("starting rollback %s: %v", workflowID, err)
		http.Error(w, "could not start the rollback", http.StatusInternalServerError)
		return
	}
	// The workflow made the approval request, so record who started it.
	event := domain.AuditEvent{Timestamp: time.Now().UTC(), Type: "access", Actor: operator, Action: "start_rollback",
		Resource: workflowID, Outcome: string(status)}
	ctx, cancel := context.WithTimeout(context.WithoutCancel(r.Context()), 5*time.Second)
	defer cancel()
	if err := c.logger.LogDecision(ctx, event); err != nil {
		log.Printf("rollback %s started by %s was not recorded: %v", workflowID, operator, err)
	}
	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(http.StatusAccepted)
	json.NewEncoder(w).Encode(map[string]string{"workflow_id": workflowID, "status": string(status)})
}

// rollbackExecutionStep stands in for a call to your deployment system.
type rollbackExecutionStep struct {
	incidentID  string
	serviceName string
}

func (s *rollbackExecutionStep) Name() string { return "execute_rollback" }

func (s *rollbackExecutionStep) Execute(ctx *workflow.WorkflowContext) (workflow.StepResult, error) {
	log.Printf("Rolling back %s for incident %s", s.serviceName, s.incidentID)
	return workflow.StepResult{Output: fmt.Sprintf("Rolled back %s for incident %s", s.serviceName, s.incidentID)}, nil
}
