package observability

import (
	"context"
	"slices"
	"strings"

	"go.opentelemetry.io/otel/attribute"
	sdktrace "go.opentelemetry.io/otel/sdk/trace"
)

// IsToolPayload reports whether an attribute holds content: tool arguments and
// results, or the messages sent to and received from the model.
func IsToolPayload(key attribute.Key) bool {
	switch key {
	case "gen_ai.tool.call.arguments", "gen_ai.tool.call.result",
		"gen_ai.input.messages", "gen_ai.output.messages", "gen_ai.system_instructions":
		return true
	}
	// The names ADK uses when it is set to the older span format.
	return strings.HasPrefix(string(key), "gcp.vertex.agent.tool_")
}

// RedactToolPayloads removes that content, and the error text of tools, from
// every span before it leaves the process, whatever ADK is set to record.
func RedactToolPayloads(next sdktrace.SpanExporter) sdktrace.SpanExporter {
	return redactingExporter{next}
}

type redactingExporter struct {
	sdktrace.SpanExporter
}

func (e redactingExporter) ExportSpans(ctx context.Context, spans []sdktrace.ReadOnlySpan) error {
	redacted := make([]sdktrace.ReadOnlySpan, len(spans))
	for i, span := range spans {
		redacted[i] = redactedSpan{span}
	}
	return e.SpanExporter.ExportSpans(ctx, redacted)
}

type redactedSpan struct {
	sdktrace.ReadOnlySpan
}

func (s redactedSpan) Attributes() []attribute.KeyValue {
	var kept []attribute.KeyValue
	for _, kv := range s.ReadOnlySpan.Attributes() {
		if !IsToolPayload(kv.Key) {
			kept = append(kept, kv)
		}
	}
	return kept
}

// isTool reports whether the span is ADK's or our own span around a tool call.
// The error text of a tool can repeat an argument, for example inside a URL.
func (s redactedSpan) isTool() bool {
	return strings.HasPrefix(s.Name(), "execute_tool") || s.Name() == "tool.execute"
}

func (s redactedSpan) Status() sdktrace.Status {
	status := s.ReadOnlySpan.Status()
	if s.isTool() {
		status.Description = ""
	}
	return status
}

func (s redactedSpan) Events() []sdktrace.Event {
	events := slices.Clone(s.ReadOnlySpan.Events())
	if s.isTool() {
		for i := range events {
			events[i].Attributes = slices.DeleteFunc(slices.Clone(events[i].Attributes), func(kv attribute.KeyValue) bool {
				return kv.Key == "exception.message"
			})
		}
	}
	return events
}
