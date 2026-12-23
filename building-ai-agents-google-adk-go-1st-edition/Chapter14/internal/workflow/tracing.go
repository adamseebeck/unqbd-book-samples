package workflow

import (
	"fmt"
	"time"

	"go.opentelemetry.io/otel"
	"go.opentelemetry.io/otel/attribute"
	"go.opentelemetry.io/otel/codes"
	"go.opentelemetry.io/otel/trace"
)

// WorkflowSpanDecorator wraps a StepExecutor with OpenTelemetry spans.
type WorkflowSpanDecorator struct {
	inner  StepExecutor
	tracer trace.Tracer
}

// NewWorkflowSpanDecorator creates a tracing wrapper for a step.
func NewWorkflowSpanDecorator(inner StepExecutor) *WorkflowSpanDecorator {
	return &WorkflowSpanDecorator{
		inner:  inner,
		tracer: otel.Tracer("incidentops.workflow"),
	}
}

// Execute runs the inner step within a span.
func (d *WorkflowSpanDecorator) Execute(ctx *WorkflowContext) (StepResult, error) {
	stepName := d.inner.Name()

	// Start from the inner context. Starting from ctx itself would make the new
	// context its own parent.
	parent := ctx.Context
	spanCtx, span := d.tracer.Start(
		parent,
		fmt.Sprintf("workflow.step.%s", stepName),
		trace.WithAttributes(
			attribute.String("workflow.step.name", stepName),
			attribute.String("workflow.id", ctx.State.ID),
			attribute.String("incident.id", ctx.IncidentID),
		),
	)
	defer span.End()

	// The inner step runs inside the span; restore the context afterwards.
	ctx.Context = spanCtx
	defer func() { ctx.Context = parent }()

	start := time.Now()
	result, err := d.inner.Execute(ctx)
	duration := time.Since(start)

	span.SetAttributes(attribute.Int64("workflow.step.duration_ms", duration.Milliseconds()))

	if err == nil {
		err = result.Error
	}
	if err != nil {
		span.RecordError(err)
		span.SetStatus(codes.Error, err.Error())
		return result, err
	}

	span.SetAttributes(
		attribute.String("workflow.step.status", string(StepStatusCompleted)),
		attribute.String("workflow.step.output_type", fmt.Sprintf("%T", result.Output)),
	)

	return result, nil
}

func (d *WorkflowSpanDecorator) Name() string {
	return d.inner.Name()
}
