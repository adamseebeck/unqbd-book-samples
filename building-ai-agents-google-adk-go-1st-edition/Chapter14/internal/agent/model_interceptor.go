package agent

import (
	"context"
	"time"

	"go.opentelemetry.io/otel"
	"go.opentelemetry.io/otel/attribute"
	"go.opentelemetry.io/otel/codes"
	"go.opentelemetry.io/otel/trace"
	"google.golang.org/genai"

	"incidentops/internal/domain"
)

// ModelSpanAttributes captures semantic attributes for model calls.
type ModelSpanAttributes struct {
	ModelVariant    string
	ThinkingLevel   genai.ThinkingLevel
	MaxOutputTokens int32
	ResponseSchema  string
}

// ModelCallInterceptor wraps model execution with detailed tracing.
type ModelCallInterceptor struct {
	inner  *AgentRunner
	tracer trace.Tracer
}

// NewModelCallInterceptor creates a tracing wrapper for the runner.
func NewModelCallInterceptor(inner *AgentRunner) *ModelCallInterceptor {
	return &ModelCallInterceptor{
		inner:  inner,
		tracer: otel.Tracer("incidentops.model"),
	}
}

// Intercept executes the model call with full telemetry.
func (m *ModelCallInterceptor) Intercept(ctx context.Context, prompt string, attrs ModelSpanAttributes) (*domain.TriageResult, error) {
	ctx, span := m.tracer.Start(
		ctx,
		"model.generate",
		trace.WithAttributes(
			attribute.String("gen_ai.request.model", attrs.ModelVariant),
			attribute.String("gen_ai.request.thinking_level", string(attrs.ThinkingLevel)),
			attribute.Int("gen_ai.request.max_tokens", int(attrs.MaxOutputTokens)),
			attribute.String("gen_ai.response.schema", attrs.ResponseSchema),
		),
	)
	defer span.End()

	// fail records the classified error, so callers can still map it to a status.
	fail := func(err error) (*domain.TriageResult, error) {
		classified := classifyModelError(err)
		span.RecordError(classified)
		span.SetStatus(codes.Error, classified.Message)
		span.SetAttributes(attribute.String("error.type", classified.TypeString()))
		return nil, classified
	}

	span.AddEvent("model.prompt.received", trace.WithAttributes(
		attribute.Int("prompt.length", len(prompt)),
	))

	start := time.Now()
	event, err := m.inner.Run(ctx, prompt)
	duration := time.Since(start)

	span.SetAttributes(attribute.Int64("gen_ai.latency_ms", duration.Milliseconds()))

	if err != nil {
		return fail(err)
	}

	span.AddEvent("model.response.generated")
	if event != nil && event.UsageMetadata != nil {
		usage := event.UsageMetadata
		span.SetAttributes(
			attribute.Int("gen_ai.usage.input_tokens", int(usage.PromptTokenCount)),
			// Thinking tokens are billed as output.
			attribute.Int("gen_ai.usage.output_tokens", int(usage.CandidatesTokenCount+usage.ThoughtsTokenCount)),
		)
	}

	raw, err := extractTextContent(event)
	if err != nil {
		return fail(err)
	}

	result, err := NewStructuredParser().Parse(raw)
	if err != nil {
		return fail(err)
	}

	return &result, nil
}
