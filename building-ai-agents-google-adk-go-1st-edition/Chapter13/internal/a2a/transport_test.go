package a2a

import (
	"bytes"
	"context"
	"encoding/json"
	"io"
	"net/http"
	"net/http/httptest"
	"strings"
	"sync"
	"testing"
	"time"

	"incidentops/internal/domain"
)

const testToken = "test-token"

// recorder keeps the handoffs that ended as dead letters.
type recorder struct{ failed []error }

func (r *recorder) Handle(ctx context.Context, req HandoffRequest, err error) error {
	r.failed = append(r.failed, err)
	return ctx.Err()
}

// countingHandler counts how often the work of a handoff really runs.
type countingHandler struct {
	A2AHandler
	mu   sync.Mutex
	runs int
}

func (h *countingHandler) HandleHandoff(ctx context.Context, req HandoffRequest) (*HandoffResponse, error) {
	h.mu.Lock()
	h.runs++
	h.mu.Unlock()
	time.Sleep(20 * time.Millisecond)
	return h.A2AHandler.HandleHandoff(ctx, req)
}

// directoryFor registers one diagnostics agent at the given address.
func directoryFor(t *testing.T, endpoint string) *InMemoryAgentDirectory {
	t.Helper()
	dir := NewInMemoryAgentDirectory()
	card := AgentCard{ID: "diagnostics-agent", Endpoint: endpoint, ContentTypes: []string{"application/json"}}
	if err := dir.Register(context.Background(), card); err != nil {
		t.Fatal(err)
	}
	return dir
}

func diagnosticsRequest(t *testing.T, id string) HandoffRequest {
	t.Helper()
	data, err := json.Marshal(AgentTask{
		Type:     "diagnostics",
		Incident: domain.Incident{ID: "INC-42", AffectedService: "checkout-api"},
	})
	if err != nil {
		t.Fatal(err)
	}
	return HandoffRequest{
		RequestID:     id,
		Context:       HandoffContext{IncidentID: "INC-42", TargetAgent: "diagnostics-agent"},
		Task:          Task{ID: "task-1", Parts: []Part{{Type: PartTypeJSON, ContentType: "application/json", Data: data}}},
		TimeoutMillis: 5000,
	}
}

func TestHandoffCarriesSession(t *testing.T) {
	propagator := NewDefaultSessionPropagator()
	agent := NewDiagnosticsAgent("diagnostics-agent", nil, propagator)
	srv := httptest.NewServer(NewA2AServer(agent, propagator, testToken).Handler())
	defer srv.Close()

	req := diagnosticsRequest(t, "req-1")
	req.Task.SessionID = "sess-7"
	session, err := propagator.Serialize(&SessionState{ID: "sess-7", History: []MessageTurn{{Role: "user", Content: "Checkout is down"}}})
	if err != nil {
		t.Fatal(err)
	}
	req.SessionData = session

	client := NewHTTPA2AClient(directoryFor(t, srv.URL), 0, RetryPolicy{}, nil, testToken)
	resp, err := client.Handoff(context.Background(), req)
	if err != nil {
		t.Fatal(err)
	}
	if !resp.Accepted || len(resp.Artifacts) != 1 {
		t.Fatalf("unexpected response: %+v", resp)
	}
	var snapshot DiagnosticSnapshot
	if err := json.Unmarshal(resp.Artifacts[0].Parts[0].Data, &snapshot); err != nil {
		t.Fatal(err)
	}
	if got := snapshot.Logs[0].Message; !strings.Contains(got, "1 earlier turns") {
		t.Errorf("the agent did not see the session: %q", got)
	}
}

func TestServerRequiresToken(t *testing.T) {
	propagator := NewDefaultSessionPropagator()
	agent := NewDiagnosticsAgent("diagnostics-agent", nil, propagator)
	for _, tc := range []struct{ server, client string }{{testToken, ""}, {testToken, "wrong"}, {"", ""}} {
		srv := httptest.NewServer(NewA2AServer(agent, propagator, tc.server).Handler())
		client := NewHTTPA2AClient(directoryFor(t, srv.URL), 0, RetryPolicy{MaxAttempts: 3}, nil, tc.client)
		_, err := client.Handoff(context.Background(), diagnosticsRequest(t, "req-1"))
		if err == nil || !strings.Contains(err.Error(), "after 1 attempts") || !strings.Contains(err.Error(), "401") {
			t.Errorf("server token %q, client token %q: got %v", tc.server, tc.client, err)
		}
		_, err = client.Send(context.Background(), A2AMessage{Target: "diagnostics-agent"})
		if err == nil || !strings.Contains(err.Error(), "401") {
			t.Errorf("message without the token: got %v", err)
		}
		srv.Close()
	}
}

func TestRepeatedRequestRunsOnce(t *testing.T) {
	propagator := NewDefaultSessionPropagator()
	handler := &countingHandler{A2AHandler: NewDiagnosticsAgent("diagnostics-agent", nil, propagator)}
	srv := httptest.NewServer(NewA2AServer(handler, propagator, testToken).Handler())
	defer srv.Close()
	client := NewHTTPA2AClient(directoryFor(t, srv.URL), 0, RetryPolicy{}, nil, testToken)

	var wg sync.WaitGroup
	answers := make([]string, 4)
	for i := range answers {
		wg.Go(func() {
			resp, err := client.Handoff(context.Background(), diagnosticsRequest(t, "req-1"))
			if err != nil {
				t.Error(err)
				return
			}
			answers[i] = resp.TaskID
		})
	}
	wg.Wait()
	for _, id := range answers {
		if id != answers[0] {
			t.Errorf("repeats got different answers: %v", answers)
		}
	}
	if _, err := client.Handoff(context.Background(), diagnosticsRequest(t, "req-2")); err != nil {
		t.Error(err)
	}
	if handler.runs != 2 {
		t.Errorf("work ran %d times, want 2", handler.runs)
	}
}

func TestRetriesUseTheSameRequestID(t *testing.T) {
	propagator := NewDefaultSessionPropagator()
	agent := NewA2AServer(NewDiagnosticsAgent("diagnostics-agent", nil, propagator), propagator, testToken).Handler()
	policy := RetryPolicy{MaxAttempts: 3, BaseDelay: time.Millisecond, MaxDelay: 5 * time.Millisecond}

	for name, fail := range map[string]func(http.ResponseWriter, *http.Request){
		"503":     func(w http.ResponseWriter, r *http.Request) { http.Error(w, "busy", http.StatusServiceUnavailable) },
		"timeout": func(w http.ResponseWriter, r *http.Request) { <-r.Context().Done() },
	} {
		t.Run(name, func(t *testing.T) {
			var mu sync.Mutex
			var ids []string
			srv := httptest.NewServer(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
				body, _ := io.ReadAll(r.Body)
				var req HandoffRequest
				json.Unmarshal(body, &req)
				mu.Lock()
				ids = append(ids, req.RequestID)
				attempt := len(ids)
				mu.Unlock()
				if attempt < 3 {
					fail(w, r)
					return
				}
				r.Body = io.NopCloser(bytes.NewReader(body))
				agent.ServeHTTP(w, r)
			}))
			defer srv.Close()

			dead := &recorder{}
			req := diagnosticsRequest(t, "")
			req.TimeoutMillis = 200
			client := NewHTTPA2AClient(directoryFor(t, srv.URL), 0, policy, dead, testToken)
			if _, err := client.Handoff(context.Background(), req); err != nil {
				t.Fatal(err)
			}
			if len(ids) != 3 || ids[0] == "" || ids[0] != ids[1] || ids[1] != ids[2] {
				t.Errorf("request IDs: %q", ids)
			}
			if len(dead.failed) != 0 {
				t.Errorf("dead letters: %v", dead.failed)
			}
		})
	}
}

func TestDeadLetters(t *testing.T) {
	srv := httptest.NewServer(http.NotFoundHandler())
	refused := srv.URL
	srv.Close()
	policy := RetryPolicy{MaxAttempts: 3, BaseDelay: 50 * time.Millisecond}

	t.Run("refused connection", func(t *testing.T) {
		dead := &recorder{}
		client := NewHTTPA2AClient(directoryFor(t, refused), 0, policy, dead, testToken)
		_, err := client.Handoff(context.Background(), diagnosticsRequest(t, "req-1"))
		if err == nil || !strings.Contains(err.Error(), "after 3 attempts") || len(dead.failed) != 1 {
			t.Errorf("got %v, dead letters %v", err, dead.failed)
		}
	})
	t.Run("caller ran out of time", func(t *testing.T) {
		busy := httptest.NewServer(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			http.Error(w, "busy", http.StatusServiceUnavailable)
		}))
		defer busy.Close()
		dead := &recorder{}
		ctx, cancel := context.WithTimeout(context.Background(), 30*time.Millisecond)
		defer cancel()
		client := NewHTTPA2AClient(directoryFor(t, busy.URL), 0, policy, dead, testToken)
		_, err := client.Handoff(ctx, diagnosticsRequest(t, "req-1"))
		if err == nil || strings.Contains(err.Error(), "dead letter handling failed") || len(dead.failed) != 1 {
			t.Errorf("got %v, dead letters %v", err, dead.failed)
		}
	})
}
