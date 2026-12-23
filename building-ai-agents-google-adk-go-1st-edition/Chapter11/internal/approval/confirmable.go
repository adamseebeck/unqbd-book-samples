package approval

import (
	"errors"
	"fmt"
	"time"

	"incidentops/internal/config"
	"incidentops/internal/domain"
	"incidentops/internal/workflow"
)

// ConfirmableStep wraps a StepExecutor with mandatory human confirmation.
type ConfirmableStep struct {
	inner      workflow.StepExecutor
	actionType domain.ActionType
	store      ApprovalStore
	config     config.ConfirmationRule
}

func NewConfirmableStep(inner workflow.StepExecutor, actionType domain.ActionType, store ApprovalStore, cfg config.ConfirmationRule) *ConfirmableStep {
	return &ConfirmableStep{inner: inner, actionType: actionType, store: store, config: cfg}
}

func (s *ConfirmableStep) Name() string { return s.inner.Name() }

func (s *ConfirmableStep) Execute(wfCtx *workflow.WorkflowContext) (workflow.StepResult, error) {
	if !s.config.RequireApproval {
		return s.inner.Execute(wfCtx)
	}

	serviceName, _ := wfCtx.SharedData["service_name"].(string)

	// Use configured timeout or default
	timeout := s.config.Timeout
	if timeout == 0 {
		timeout = 15 * time.Minute
	}

	// Pass the workflow context, so the request records the workflow's trace.
	approvalID, err := RequireConfirmation(
		wfCtx,
		s.store,
		s.actionType,
		wfCtx.State.ID, // workflowID
		wfCtx.StepName,
		wfCtx.IncidentID,
		serviceName,
		fmt.Sprintf("Step %s requires confirmation for %s", wfCtx.StepName, s.actionType),
		timeout,
	)

	if errors.Is(err, ErrApprovalPending) {
		return workflow.StepResult{
			Status: workflow.StepStatusPending,
			Output: map[string]string{"approval_id": approvalID},
		}, err
	}
	if err != nil {
		return workflow.StepResult{Status: workflow.StepStatusFailed}, err
	}

	// Approval granted, execute inner step
	return s.inner.Execute(wfCtx)
}
