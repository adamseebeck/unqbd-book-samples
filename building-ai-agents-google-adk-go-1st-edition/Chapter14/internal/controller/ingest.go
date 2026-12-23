package controller

import (
	"errors"

	"incidentops/internal/domain"
	"incidentops/internal/workflow"
)

// alertIngestionStep captures incoming alert data for workflow processing.
type alertIngestionStep struct{}

// Name returns the step identifier.
func (s *alertIngestionStep) Name() string { return "ingest_alert" }

// Execute stores the alert fingerprint in shared data and returns the alert ID.
func (s *alertIngestionStep) Execute(ctx *workflow.WorkflowContext) (workflow.StepResult, error) {
	alert, ok := ctx.SharedData["alert"].(domain.Alert)
	if !ok {
		return workflow.StepResult{}, errors.New("alert not found in shared data")
	}

	ctx.SharedData["alert_fingerprint"] = alert.Fingerprint

	return workflow.StepResult{
		Name:   s.Name(),
		Status: workflow.StepStatusCompleted,
		Output: alert.ID,
	}, nil
}
