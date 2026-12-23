package a2a

import (
	"context"
	"maps"

	"go.opentelemetry.io/otel/propagation"
	"go.opentelemetry.io/otel/trace"
)

// A2ATracePropagator handles trace context injection and extraction for A2A messages.
type A2ATracePropagator struct {
	propagator propagation.TraceContext
}

// NewA2ATracePropagator creates a propagator using W3C Trace Context.
func NewA2ATracePropagator() *A2ATracePropagator {
	return &A2ATracePropagator{
		propagator: propagation.TraceContext{},
	}
}

// Inject serializes trace context into the A2A message task metadata.
func (p *A2ATracePropagator) Inject(ctx context.Context, msg *A2AMessage) {
	// Work on a copy: another goroutine may be sending the same task.
	metadata := make(map[string]string)
	maps.Copy(metadata, msg.Task.Metadata)
	p.propagator.Inject(ctx, propagation.MapCarrier(metadata))
	msg.Task.Metadata = metadata
}

// Extract deserializes trace context from the A2A message task metadata.
func (p *A2ATracePropagator) Extract(ctx context.Context, msg A2AMessage) context.Context {
	carrier := propagation.MapCarrier(msg.Task.Metadata)
	return p.propagator.Extract(ctx, carrier)
}

// ExtractSpanContext retrieves the span context from message metadata for manual linking.
// Returns an empty SpanContext if no valid trace context is present.
func (p *A2ATracePropagator) ExtractSpanContext(msg A2AMessage) trace.SpanContext {
	carrier := propagation.MapCarrier(msg.Task.Metadata)
	ctx := p.propagator.Extract(context.Background(), carrier)
	return trace.SpanContextFromContext(ctx)
}

// TracedClient sends the caller's trace context with every message and handoff.
type TracedClient struct {
	A2AClient
	propagator *A2ATracePropagator
}

// NewTracedClient wraps a client. The wrapper is an A2AClient too.
func NewTracedClient(inner A2AClient) *TracedClient {
	return &TracedClient{A2AClient: inner, propagator: NewA2ATracePropagator()}
}

func (c *TracedClient) Send(ctx context.Context, msg A2AMessage) (*A2AMessage, error) {
	c.propagator.Inject(ctx, &msg)
	return c.A2AClient.Send(ctx, msg)
}

func (c *TracedClient) Handoff(ctx context.Context, req HandoffRequest) (*HandoffResponse, error) {
	msg := A2AMessage{Task: req.Task}
	c.propagator.Inject(ctx, &msg)
	req.Task = msg.Task
	return c.A2AClient.Handoff(ctx, req)
}

// TracedHandler continues the sender's trace in the receiving agent.
type TracedHandler struct {
	A2AHandler
	propagator *A2ATracePropagator
}

// NewTracedHandler wraps a handler. The wrapper is an A2AHandler too.
func NewTracedHandler(inner A2AHandler) *TracedHandler {
	return &TracedHandler{A2AHandler: inner, propagator: NewA2ATracePropagator()}
}

func (h *TracedHandler) HandleMessage(ctx context.Context, msg A2AMessage) (*A2AMessage, error) {
	return h.A2AHandler.HandleMessage(h.propagator.Extract(ctx, msg), msg)
}

func (h *TracedHandler) HandleHandoff(ctx context.Context, req HandoffRequest) (*HandoffResponse, error) {
	return h.A2AHandler.HandleHandoff(h.propagator.Extract(ctx, A2AMessage{Task: req.Task}), req)
}
