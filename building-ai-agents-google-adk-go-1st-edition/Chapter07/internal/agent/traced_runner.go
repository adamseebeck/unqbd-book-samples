package agent

import (
	"context"
	"fmt"
	"strings"
	"time"

	"go.opentelemetry.io/otel/attribute"
	"go.opentelemetry.io/otel/codes"
	"go.opentelemetry.io/otel/trace"
	"google.golang.org/adk/v2/session"

	"incidentops/internal/domain"
	"incidentops/internal/observability"
)

// extractTextContent extracts the JSON text payload from an ADK event.
func extractTextContent(event *session.Event) ([]byte, error) {
	if event == nil {
		return nil, fmt.Errorf("nil event received")
	}

	if event.ErrorCode != "" {
		return nil, fmt.Errorf("model returned no answer: %s", event.ErrorCode)
	}

	if event.Content == nil {
		return nil, fmt.Errorf("event content is nil")
	}

	var text strings.Builder
	for _, part := range event.Content.Parts {
		text.WriteString(part.Text)
	}

	if text.Len() == 0 {
		return nil, fmt.Errorf("no text content in event")
	}

	return []byte(text.String()), nil
}

// TracedRunner wraps AgentRunner with tracing and structured output handling.
type TracedRunner struct {
	inner  *AgentRunner
	parser *StructuredParser
	tracer trace.Tracer
}

// NewTracedRunner creates an instrumented runner for the request.
func NewTracedRunner(inner *AgentRunner, parser *StructuredParser) *TracedRunner {
	return &TracedRunner{
		inner:  inner,
		parser: parser,
		tracer: observability.Tracer(),
	}
}

// Run executes the model call with tracing and parses structured output.
func (r *TracedRunner) Run(ctx context.Context, prompt string) (domain.TriageResult, error) {
	ctx, span := r.tracer.Start(ctx, "agent.run",
		trace.WithAttributes(
			attribute.String("prompt.length", fmt.Sprintf("%d", len(prompt))),
		),
	)
	defer span.End()

	start := time.Now()

	event, err := r.inner.Run(ctx, prompt)
	duration := time.Since(start)

	span.SetAttributes(attribute.Int64("duration_ms", duration.Milliseconds()))

	if err != nil {
		classified := classifyModelError(err)
		span.SetStatus(codes.Error, classified.Message)
		span.SetAttributes(attribute.String("error.type", classified.TypeString()))
		return domain.TriageResult{}, classified
	}

	raw, err := extractTextContent(event)
	if err != nil {
		span.SetStatus(codes.Error, "content extraction failed")
		return domain.TriageResult{}, &ModelError{
			Type:    ErrorTypeValidation,
			Message: err.Error(),
			Err:     err,
		}
	}

	span.SetAttributes(attribute.Int("response.size", len(raw)))

	result, err := r.parser.Parse(raw)
	if err != nil {
		span.SetStatus(codes.Error, "structured output validation failed")
		span.SetAttributes(attribute.String("validation.error", err.Error()))
		return domain.TriageResult{}, classifyModelError(err)
	}

	span.SetAttributes(
		attribute.String("result.severity", result.Severity),
		attribute.Int("result.steps_count", len(result.NextSteps)),
	)

	return result, nil
}
