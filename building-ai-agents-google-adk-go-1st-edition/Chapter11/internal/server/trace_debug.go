package server

import (
	"context"
	"encoding/json"
	"net/http"
	"sync"
	"time"

	"go.opentelemetry.io/otel/sdk/trace"

	"incidentops/internal/observability"
)

// ActiveTraceInfo represents a snapshot of an active or recently finished span.
type ActiveTraceInfo struct {
	TraceID    string            `json:"trace_id"`
	SpanID     string            `json:"span_id"`
	Operation  string            `json:"operation"`
	StartTime  time.Time         `json:"start_time"`
	Duration   string            `json:"duration"`
	Attributes map[string]string `json:"attributes"`
}

// maxRecentSpans bounds how many finished spans the handler remembers.
const maxRecentSpans = 100

// TraceDebugHandler exposes active and recent spans for debugging. It is a
// span processor: register it on the tracer provider so it sees every span.
type TraceDebugHandler struct {
	mu     sync.RWMutex
	active map[string]trace.ReadOnlySpan
	recent []trace.ReadOnlySpan
}

// NewTraceDebugHandler creates a handler and registers it with the provider.
func NewTraceDebugHandler(provider *trace.TracerProvider) *TraceDebugHandler {
	h := &TraceDebugHandler{active: make(map[string]trace.ReadOnlySpan)}
	provider.RegisterSpanProcessor(h)
	return h
}

// OnStart records a span that has begun.
func (h *TraceDebugHandler) OnStart(_ context.Context, span trace.ReadWriteSpan) {
	h.mu.Lock()
	defer h.mu.Unlock()
	h.active[span.SpanContext().SpanID().String()] = span
}

// OnEnd moves a finished span to the recent list.
func (h *TraceDebugHandler) OnEnd(span trace.ReadOnlySpan) {
	h.mu.Lock()
	defer h.mu.Unlock()
	delete(h.active, span.SpanContext().SpanID().String())
	h.recent = append(h.recent, span)
	if len(h.recent) > maxRecentSpans {
		h.recent = h.recent[1:]
	}
}

// Shutdown and ForceFlush complete the SpanProcessor interface.
func (h *TraceDebugHandler) Shutdown(context.Context) error   { return nil }
func (h *TraceDebugHandler) ForceFlush(context.Context) error { return nil }

func describeSpan(span trace.ReadOnlySpan) ActiveTraceInfo {
	end := span.EndTime()
	if end.IsZero() {
		end = time.Now()
	}
	attributes := make(map[string]string)
	for _, kv := range span.Attributes() {
		if !observability.IsToolPayload(kv.Key) {
			attributes[string(kv.Key)] = kv.Value.String()
		}
	}
	return ActiveTraceInfo{
		TraceID:    span.SpanContext().TraceID().String(),
		SpanID:     span.SpanContext().SpanID().String(),
		Operation:  span.Name(),
		StartTime:  span.StartTime(),
		Duration:   end.Sub(span.StartTime()).String(),
		Attributes: attributes,
	}
}

// ServeHTTP handles requests for trace debug information.
func (h *TraceDebugHandler) ServeHTTP(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodGet {
		http.Error(w, "Method not allowed", http.StatusMethodNotAllowed)
		return
	}

	h.mu.RLock()
	spans := make([]trace.ReadOnlySpan, 0, len(h.active)+len(h.recent))
	for _, span := range h.active {
		spans = append(spans, span)
	}
	spans = append(spans, h.recent...)
	h.mu.RUnlock()

	infos := make([]ActiveTraceInfo, 0, len(spans))
	for _, span := range spans {
		infos = append(infos, describeSpan(span))
	}

	w.Header().Set("Content-Type", "application/json")
	json.NewEncoder(w).Encode(infos)
}
