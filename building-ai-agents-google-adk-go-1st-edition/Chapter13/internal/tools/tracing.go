package tools

import (
	"context"
	"encoding/json"
	"fmt"
	"time"

	"go.opentelemetry.io/otel"
	"go.opentelemetry.io/otel/attribute"
	"go.opentelemetry.io/otel/codes"
	"go.opentelemetry.io/otel/trace"
)

// ToolExecutionTracer wraps a Tool with OpenTelemetry spans.
type ToolExecutionTracer struct {
	inner  Tool
	tracer trace.Tracer
}

// NewToolExecutionTracer creates a tracing wrapper for a tool.
func NewToolExecutionTracer(inner Tool) *ToolExecutionTracer {
	return &ToolExecutionTracer{
		inner:  inner,
		tracer: otel.Tracer("incidentops.tools"),
	}
}

// Name returns the wrapped tool's name.
func (t *ToolExecutionTracer) Name() string {
	return t.inner.Name()
}

// Description returns the wrapped tool's description.
func (t *ToolExecutionTracer) Description() string {
	return t.inner.Description()
}

// Parameters returns the wrapped tool's JSON schema.
func (t *ToolExecutionTracer) Parameters() map[string]interface{} {
	return t.inner.Parameters()
}

// Execute runs the tool within a span.
func (t *ToolExecutionTracer) Execute(ctx context.Context, params json.RawMessage) (interface{}, error) {
	ctx, span := t.tracer.Start(
		ctx,
		"tool.execute",
		trace.WithAttributes(
			attribute.String("tool.name", t.inner.Name()),
			attribute.String("tool.description", t.inner.Description()),
			attribute.Int("tool.params.length", len(params)),
		),
	)
	defer span.End()

	var paramKeys []string
	var paramMap map[string]interface{}
	if err := json.Unmarshal(params, &paramMap); err == nil {
		for k := range paramMap {
			paramKeys = append(paramKeys, k)
		}
	}
	span.AddEvent("tool.params.keys", trace.WithAttributes(
		attribute.StringSlice("keys", paramKeys),
	))

	start := time.Now()
	result, err := t.inner.Execute(ctx, params)
	duration := time.Since(start)

	span.SetAttributes(attribute.Int64("tool.duration_ms", duration.Milliseconds()))

	if err != nil {
		span.RecordError(err)
		span.SetStatus(codes.Error, err.Error())
		span.SetAttributes(attribute.Bool("tool.error", true))
		return nil, err
	}

	span.SetAttributes(
		attribute.String("tool.result.type", fmt.Sprintf("%T", result)),
		attribute.Bool("tool.success", true),
	)

	return result, nil
}
