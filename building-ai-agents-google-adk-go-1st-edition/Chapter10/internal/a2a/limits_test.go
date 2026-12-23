package a2a

import (
	"context"
	"math"
	"testing"
	"time"
)

// budgetHandler reports how much time the server gave it.
type budgetHandler struct {
	A2AHandler
	left time.Duration
}

func (h *budgetHandler) HandleHandoff(ctx context.Context, req HandoffRequest) (*HandoffResponse, error) {
	deadline, _ := ctx.Deadline()
	h.left = time.Until(deadline)
	return &HandoffResponse{Accepted: true}, nil
}

func TestCallersGetAtMostFiveMinutes(t *testing.T) {
	for millis, want := range map[int64]time.Duration{0: 30 * time.Second, 5000: 5 * time.Second, 3_600_000: 5 * time.Minute, math.MaxInt64: 5 * time.Minute} {
		handler := &budgetHandler{}
		server := NewA2AServer(handler, NewDefaultSessionPropagator(), testToken)
		if _, err := server.process(context.Background(), HandoffRequest{RequestID: "r-1", TimeoutMillis: millis}); err != nil {
			t.Fatal(err)
		}
		if handler.left > want || handler.left < want-2*time.Second {
			t.Errorf("%d ms gave the handler %v, want %v", millis, handler.left, want)
		}
	}
}

func TestSessionsLiveAtMostAnHour(t *testing.T) {
	ctx, propagator := context.Background(), NewDefaultSessionPropagator()
	far, past := time.Now().AddDate(100, 0, 0), time.Now().Add(-time.Minute)
	for id, expires := range map[string]*time.Time{"none": nil, "far": &far, "past": &past} {
		if _, err := propagator.Inject(ctx, &SessionState{ID: id, ExpiresAt: expires}); err != nil {
			t.Fatal(err)
		}
	}
	for _, id := range []string{"none", "far"} {
		state, err := propagator.Extract(ctx, id)
		if err != nil {
			t.Errorf("%s: %v", id, err)
		} else if time.Until(*state.ExpiresAt) > time.Hour {
			t.Errorf("%s: kept until %v", id, state.ExpiresAt)
		}
	}
	if _, err := propagator.Extract(ctx, "past"); err == nil {
		t.Error("an expired session was handed out")
	}
}
