package approval

import (
	"context"
	"fmt"

	"go.opentelemetry.io/otel"
	"go.opentelemetry.io/otel/attribute"
	"go.opentelemetry.io/otel/trace"

	"incidentops/internal/domain"
)

// ApprovalSpanLinker creates links between pre-approval and post-approval spans.
type ApprovalSpanLinker struct {
	tracer trace.Tracer
}

// NewApprovalSpanLinker initializes the linker.
func NewApprovalSpanLinker() *ApprovalSpanLinker {
	return &ApprovalSpanLinker{
		tracer: otel.Tracer("incidentops.approval"),
	}
}

// Link creates a new span linked to the original approval request span.
func (l *ApprovalSpanLinker) Link(ctx context.Context, req domain.ApprovalRequest, action string) (context.Context, trace.Span) {
	traceID, err := trace.TraceIDFromHex(req.TraceID)
	if err != nil {
		ctx, span := l.tracer.Start(ctx, "approval.resolved")
		span.SetAttributes(attribute.String("approval.id", req.ID))
		span.RecordError(fmt.Errorf("invalid trace ID: %w", err))
		return ctx, span
	}

	spanID, err := trace.SpanIDFromHex(req.SpanID)
	if err != nil {
		ctx, span := l.tracer.Start(ctx, "approval.resolved")
		span.SetAttributes(attribute.String("approval.id", req.ID))
		span.RecordError(fmt.Errorf("invalid span ID: %w", err))
		return ctx, span
	}

	originalSpanContext := trace.NewSpanContext(trace.SpanContextConfig{
		TraceID:    traceID,
		SpanID:     spanID,
		TraceFlags: trace.FlagsSampled,
	})

	ctx, span := l.tracer.Start(
		ctx,
		"approval.resolved",
		trace.WithLinks(trace.Link{
			SpanContext: originalSpanContext,
			Attributes: []attribute.KeyValue{
				attribute.String("approval.id", req.ID),
				attribute.String("approval.action", action),
				attribute.String("linked.span.kind", "approval.request"),
			},
		}),
		trace.WithAttributes(
			attribute.String("approval.id", req.ID),
			attribute.String("approval.status", string(req.Status)),
			attribute.String("approval.actor", req.ApprovedBy),
			attribute.String("incident.id", req.IncidentID),
		),
	)

	return ctx, span
}
