package controller

import (
	"context"
	"encoding/json"
	"fmt"
	"time"

	"incidentops/internal/a2a"
	"incidentops/internal/domain"
	"incidentops/internal/workflow"
)

type alertIngestionStep struct{ alert domain.Alert }

func (s *alertIngestionStep) Execute(ctx *workflow.WorkflowContext) (workflow.StepResult, error) {
	ctx.SharedData["alert_fingerprint"] = s.alert.Fingerprint
	return workflow.StepResult{Output: s.alert.ID}, nil
}

func (s *alertIngestionStep) Name() string { return "ingest_alert" }

type classificationStep struct{ incident domain.Incident }

func (s *classificationStep) Execute(ctx *workflow.WorkflowContext) (workflow.StepResult, error) {
	return workflow.StepResult{Output: s.incident.Severity}, nil
}

func (s *classificationStep) Name() string { return "classify_severity" }

type runbookLookupStep struct{ serviceName string }

func (s *runbookLookupStep) Execute(ctx *workflow.WorkflowContext) (workflow.StepResult, error) {
	return workflow.StepResult{Output: fmt.Sprintf("runbook-%s", s.serviceName)}, nil
}

func (s *runbookLookupStep) Name() string { return "lookup_runbook" }

type diagnosticHandoffStep struct {
	client     a2a.A2AClient
	baseTask   a2a.AgentTask
	capability string
}

func (s *diagnosticHandoffStep) Execute(ctx *workflow.WorkflowContext) (workflow.StepResult, error) {
	taskData, err := json.Marshal(s.baseTask)
	if err != nil {
		return workflow.StepResult{}, fmt.Errorf("failed to marshal task: %w", err)
	}

	req := a2a.HandoffRequest{
		RequestID: fmt.Sprintf("%s-%s-%d", s.capability, ctx.IncidentID, ctx.State.CreatedAt.UnixNano()),
		Context: a2a.HandoffContext{
			IncidentID:  ctx.IncidentID,
			TargetAgent: a2a.AgentID("diagnostics-agent"),
			Reason:      s.capability,
			Severity:    s.baseTask.Incident.Severity.String(),
		},
		Task: a2a.Task{
			ID:            fmt.Sprintf("task-%s-%s", s.capability, ctx.IncidentID),
			State:         a2a.TaskStateSubmitted,
			Parts:         []a2a.Part{{Type: a2a.PartTypeJSON, ContentType: "application/json", Data: taskData}},
			CreatedAt:     time.Now(),
			UpdatedAt:     time.Now(),
			TimeoutMillis: 25000,
		},
		TimeoutMillis: 30000,
	}

	resp, err := s.client.Handoff(ctx, req)
	if err != nil {
		return workflow.StepResult{}, err
	}

	if !resp.Accepted {
		return workflow.StepResult{}, fmt.Errorf("handoff rejected: %s", resp.Message)
	}

	if len(resp.Artifacts) > 0 {
		return workflow.StepResult{Output: &resp.Artifacts[0]}, nil
	}

	return workflow.StepResult{Output: &a2a.Artifact{}}, nil
}

func (s *diagnosticHandoffStep) Name() string { return s.capability }

type severityReassessmentStep struct{ incident domain.Incident }

func (s *severityReassessmentStep) Execute(ctx *workflow.WorkflowContext) (workflow.StepResult, error) {
	// After a reload from a JSON store the counter comes back as float64.
	currentIter := 0
	switch v := ctx.SharedData["iteration"].(type) {
	case int:
		currentIter = v
	case float64:
		currentIter = int(v)
	}
	ctx.SharedData["iteration"] = currentIter + 1

	confidence := 0.5 + (float64(currentIter) * 0.1)

	return workflow.StepResult{
		Output: map[string]interface{}{
			"severity":   s.incident.Severity,
			"confidence": confidence,
			"iteration":  currentIter,
		},
	}, nil
}

func (s *severityReassessmentStep) Name() string { return "reassess_severity" }

type severityConfidenceCondition struct{ targetConfidence float64 }

func (c *severityConfidenceCondition) ShouldContinue(ctx *workflow.WorkflowContext, iteration int) bool {
	prevResult, ok := ctx.State.StepResults[fmt.Sprintf("reassess_severity-iter-%d", iteration-1)]
	if ok && prevResult.Error == nil {
		if output, ok := prevResult.Output.(map[string]interface{}); ok {
			if conf, ok := output["confidence"].(float64); ok {
				return conf < c.targetConfidence
			}
		}
	}
	return true
}

type IncidentWorkflowController struct {
	store       workflow.WorkflowStore
	a2aClient   a2a.A2AClient
	pluginChain *workflow.PluginChain
}

func NewIncidentWorkflowController(store workflow.WorkflowStore, client a2a.A2AClient, plugins *workflow.PluginChain) *IncidentWorkflowController {
	return &IncidentWorkflowController{store: store, a2aClient: client, pluginChain: plugins}
}

// withPlugins applies the recovery plugins to every step, whatever the
// orchestration pattern.
func (c *IncidentWorkflowController) withPlugins(steps []workflow.WorkflowStep) []workflow.WorkflowStep {
	wrapped := make([]workflow.WorkflowStep, len(steps))
	for i, step := range steps {
		wrapped[i] = c.pluginChain.Wrap(step)
	}
	return wrapped
}

// newWorkflowContext prepares a fresh run. The prefix tells the workflows of one incident apart.
func newWorkflowContext(ctx context.Context, prefix string, incident domain.Incident, shared map[string]interface{}) *workflow.WorkflowContext {
	return &workflow.WorkflowContext{
		Context:    ctx,
		IncidentID: incident.ID,
		SharedData: shared,
		State: workflow.WorkflowState{
			ID:         prefix + incident.ID,
			IncidentID: incident.ID,
			Status:     workflow.StepStatusPending,
			CreatedAt:  time.Now(),
		},
	}
}

func (c *IncidentWorkflowController) RunTriageSequence(ctx context.Context, incident domain.Incident, alert domain.Alert) error {
	wctx := newWorkflowContext(ctx, "wf-", incident, map[string]interface{}{
		"incident": incident,
		"alert":    alert,
	})

	steps := []workflow.WorkflowStep{
		{
			Name:      "ingest_alert",
			Executor:  &alertIngestionStep{alert: alert},
			Retryable: false,
		},
		{
			Name:       "classify_severity",
			Executor:   &classificationStep{incident: incident},
			Retryable:  true,
			MaxRetries: 2,
		},
		{
			Name:       "lookup_runbook",
			Executor:   &runbookLookupStep{serviceName: incident.AffectedService},
			Retryable:  true,
			MaxRetries: 3,
		},
	}

	return workflow.Run(c.store, wctx, workflow.NewSequentialOrchestrator(c.withPlugins(steps)))
}

func (c *IncidentWorkflowController) RunDiagnosticsParallel(ctx context.Context, incident domain.Incident, alert domain.Alert) (*a2a.DiagnosticSnapshot, error) {
	wctx := newWorkflowContext(ctx, "diag-wf-", incident, map[string]interface{}{})

	baseTask := a2a.AgentTask{
		Type:         "diagnostics",
		Incident:     incident,
		Alert:        alert,
		Instructions: "Collect comprehensive diagnostic data",
		Deadline:     time.Now().Add(30 * time.Second),
	}

	var steps []workflow.WorkflowStep
	for _, capability := range []string{"fetch_logs", "fetch_metrics", "fetch_deploy_state"} {
		steps = append(steps, workflow.WorkflowStep{
			Name:       capability,
			Executor:   &diagnosticHandoffStep{client: c.a2aClient, baseTask: baseTask, capability: capability},
			Retryable:  true,
			MaxRetries: 2,
		})
	}

	// A partial failure still returns what was collected, together with the error.
	runErr := workflow.Run(c.store, wctx, workflow.NewParallelOrchestrator(c.withPlugins(steps)))

	snapshot := &a2a.DiagnosticSnapshot{
		IncidentID:  incident.ID,
		ServiceName: incident.AffectedService,
		Logs:        []a2a.LogEntry{},
		Metrics:     make(map[string]float64),
		DeployState: a2a.DeployState{},
		CollectedAt: time.Now(),
	}

	if part, ok := diagnosticsFrom(wctx, "fetch_logs"); ok {
		snapshot.Logs = part.Logs
	}
	if part, ok := diagnosticsFrom(wctx, "fetch_metrics"); ok {
		snapshot.Metrics = part.Metrics
	}
	if part, ok := diagnosticsFrom(wctx, "fetch_deploy_state"); ok {
		snapshot.DeployState = part.DeployState
	}

	return snapshot, runErr
}

// diagnosticsFrom decodes the snapshot a completed handoff step returned.
func diagnosticsFrom(wctx *workflow.WorkflowContext, step string) (a2a.DiagnosticSnapshot, bool) {
	var snapshot a2a.DiagnosticSnapshot
	result, ok := wctx.State.StepResults[step]
	if !ok || result.Status != workflow.StepStatusCompleted {
		return snapshot, false
	}
	artifact, ok := result.Output.(*a2a.Artifact)
	if !ok {
		return snapshot, false
	}
	for _, part := range artifact.Parts {
		if part.Type == a2a.PartTypeJSON && json.Unmarshal(part.Data, &snapshot) == nil {
			return snapshot, true
		}
	}
	return snapshot, false
}

func (c *IncidentWorkflowController) RunRefinementLoop(ctx context.Context, incident domain.Incident, alert domain.Alert, maxIterations int) error {
	wctx := newWorkflowContext(ctx, "refine-wf-", incident, map[string]interface{}{
		"iteration": 0,
		"severity":  incident.Severity,
		"alert":     alert,
	})

	step := workflow.WorkflowStep{
		Name:       "reassess_severity",
		Executor:   &severityReassessmentStep{incident: incident},
		Retryable:  true,
		MaxRetries: 1,
	}

	condition := &severityConfidenceCondition{targetConfidence: 0.9}

	orch, err := workflow.NewLoopOrchestrator(c.pluginChain.Wrap(step), condition, maxIterations)
	if err != nil {
		return err
	}

	return workflow.Run(c.store, wctx, orch)
}
