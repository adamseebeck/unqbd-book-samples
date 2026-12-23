package a2a

import (
	"bytes"
	"context"
	"encoding/json"
	"errors"
	"fmt"
	"io"
	"log"
	"net"
	"net/http"
	"slices"
	"sync"
	"time"

	"incidentops/internal/bearer"
)

// RetryPolicy configures retry behavior for failed handoffs. RetryableStates
// lists the HTTP statuses to retry; the default is 502, 503 and 504.
type RetryPolicy struct {
	MaxAttempts     int
	BaseDelay       time.Duration
	MaxDelay        time.Duration
	RetryableStates []int
}

// DeadLetterHandler processes permanently failed handoffs.
type DeadLetterHandler interface {
	Handle(ctx context.Context, req HandoffRequest, err error) error
}

// deadLetterLogger implements DeadLetterHandler for testing and examples.
type deadLetterLogger struct{}

func (d *deadLetterLogger) Handle(ctx context.Context, req HandoffRequest, err error) error {
	log.Printf("DEAD LETTER: Handoff %s failed permanently: %v", req.RequestID, err)
	return nil
}

// A2AClient sends messages to remote agents.
type A2AClient interface {
	Send(ctx context.Context, msg A2AMessage) (*A2AMessage, error)
	Handoff(ctx context.Context, req HandoffRequest) (*HandoffResponse, error)
}

// HTTPA2AClient implements A2AClient over HTTP.
type HTTPA2AClient struct {
	directory   AgentDirectory
	httpClient  *http.Client
	timeout     time.Duration
	retryPolicy RetryPolicy
	deadLetter  DeadLetterHandler
	token       string
}

// NewHTTPA2AClient creates a client with the specified directory and timeout.
// token is the shared token the receiving agents expect.
func NewHTTPA2AClient(directory AgentDirectory, timeout time.Duration, retryPolicy RetryPolicy, deadLetter DeadLetterHandler, token string) *HTTPA2AClient {
	if timeout == 0 {
		timeout = 30 * time.Second
	}
	if retryPolicy.MaxAttempts < 1 {
		retryPolicy.MaxAttempts = 1
	}
	if retryPolicy.RetryableStates == nil {
		retryPolicy.RetryableStates = []int{http.StatusBadGateway, http.StatusServiceUnavailable, http.StatusGatewayTimeout}
	}
	return &HTTPA2AClient{
		directory:   directory,
		httpClient:  &http.Client{Timeout: timeout},
		timeout:     timeout,
		retryPolicy: retryPolicy,
		deadLetter:  deadLetter,
		token:       token,
	}
}

// resolve looks up an agent and checks that it accepts JSON.
func (c *HTTPA2AClient) resolve(ctx context.Context, id AgentID) (*AgentCard, error) {
	card, err := c.directory.Lookup(ctx, id)
	if err != nil {
		return nil, fmt.Errorf("lookup target agent %s: %w", id, err)
	}
	if !slices.Contains(card.ContentTypes, "application/json") {
		return nil, fmt.Errorf("agent %s does not support application/json", id)
	}
	return card, nil
}

// post sends in as JSON with the shared token and decodes the answer into out.
func (c *HTTPA2AClient) post(ctx context.Context, endpoint string, in, out any) error {
	payload, err := json.Marshal(in)
	if err != nil {
		return fmt.Errorf("marshal request: %w", err)
	}

	req, err := http.NewRequestWithContext(ctx, "POST", endpoint, bytes.NewReader(payload))
	if err != nil {
		return fmt.Errorf("create request: %w", err)
	}

	req.Header.Set("Content-Type", "application/json")
	req.Header.Set("Authorization", "Bearer "+c.token)
	req.Header.Set("X-A2A-Version", "1.0")

	resp, err := c.httpClient.Do(req)
	if err != nil {
		return fmt.Errorf("send request: %w", err)
	}
	defer resp.Body.Close()

	if resp.StatusCode != http.StatusOK && resp.StatusCode != http.StatusAccepted {
		body, _ := io.ReadAll(resp.Body)
		return &statusError{code: resp.StatusCode, body: string(body)}
	}

	if err := json.NewDecoder(resp.Body).Decode(out); err != nil {
		return fmt.Errorf("decode response: %w", err)
	}
	return nil
}

// Send transmits a message to the target agent.
func (c *HTTPA2AClient) Send(ctx context.Context, msg A2AMessage) (*A2AMessage, error) {
	card, err := c.resolve(ctx, msg.Target)
	if err != nil {
		return nil, err
	}

	var response A2AMessage
	if err := c.post(ctx, card.Endpoint+"/a2a/message", msg, &response); err != nil {
		return nil, err
	}
	return &response, nil
}

// Handoff initiates a handoff to the target agent specified in the request context.
func (c *HTTPA2AClient) Handoff(ctx context.Context, req HandoffRequest) (*HandoffResponse, error) {
	card, err := c.resolve(ctx, req.Context.TargetAgent)
	if err != nil {
		return nil, err
	}

	// Every attempt sends this ID, so the receiver can recognize a repeat.
	if req.RequestID == "" {
		req.RequestID = generateID("req")
	}

	var lastErr error
	attempt := 0
	for attempt == 0 || ctx.Err() == nil {
		attempt++
		resp, err := c.executeHandoff(ctx, card.Endpoint+"/handoff", req)
		if err == nil {
			return resp, nil
		}

		lastErr = err
		if !c.isRetryable(err) || attempt == c.retryPolicy.MaxAttempts {
			break
		}

		select {
		case <-time.After(c.calculateBackoff(attempt)):
		case <-ctx.Done():
		}
	}

	if c.deadLetter != nil {
		// The dead letter must be written even when the caller's time has run out.
		if dlErr := c.deadLetter.Handle(context.WithoutCancel(ctx), req, lastErr); dlErr != nil {
			return nil, fmt.Errorf("handoff failed and dead letter handling failed: %v / %v", lastErr, dlErr)
		}
	}

	return nil, fmt.Errorf("handoff failed after %d attempts: %w", attempt, lastErr)
}

func (c *HTTPA2AClient) executeHandoff(ctx context.Context, endpoint string, req HandoffRequest) (*HandoffResponse, error) {
	if req.TimeoutMillis > 0 {
		var cancel context.CancelFunc
		ctx, cancel = context.WithTimeout(ctx, time.Duration(req.TimeoutMillis)*time.Millisecond)
		defer cancel()
	}

	var response HandoffResponse
	if err := c.post(ctx, endpoint, req, &response); err != nil {
		return nil, err
	}
	return &response, nil
}

// statusError reports a request the remote agent answered with an error status.
type statusError struct {
	code int
	body string
}

func (e *statusError) Error() string {
	return fmt.Sprintf("agent returned %d: %s", e.code, e.body)
}

func (c *HTTPA2AClient) isRetryable(err error) bool {
	var rejected *statusError
	if errors.As(err, &rejected) {
		return slices.Contains(c.retryPolicy.RetryableStates, rejected.code)
	}
	// Refused, reset and timed-out connections all surface as a net.Error.
	var netErr net.Error
	return errors.As(err, &netErr)
}

func (c *HTTPA2AClient) calculateBackoff(attempt int) time.Duration {
	delay := c.retryPolicy.BaseDelay * time.Duration(1<<(attempt-1))
	if c.retryPolicy.MaxDelay > 0 && delay > c.retryPolicy.MaxDelay {
		return c.retryPolicy.MaxDelay
	}
	return delay
}

// A2AHandler processes incoming A2A messages and handoffs.
type A2AHandler interface {
	HandleMessage(ctx context.Context, msg A2AMessage) (*A2AMessage, error)
	HandleHandoff(ctx context.Context, req HandoffRequest) (*HandoffResponse, error)
	GetAgentCard() AgentCard
}

// answerTTL is how long the server remembers its answer to a handoff.
const answerTTL = 5 * time.Minute

// A2AServer provides HTTP endpoints for A2A communication.
type A2AServer struct {
	handler    A2AHandler
	propagator SessionPropagator
	mux        *http.ServeMux
	answers    sync.Map // RequestID -> function that returns the answer
}

// NewA2AServer creates an HTTP server for A2A endpoints. Only callers that send
// the shared token get past the agent card.
func NewA2AServer(handler A2AHandler, propagator SessionPropagator, token string) *A2AServer {
	s := &A2AServer{
		handler:    handler,
		propagator: propagator,
		mux:        http.NewServeMux(),
	}
	s.mux.Handle("POST /a2a/message", bearer.RequireToken(token, http.HandlerFunc(s.handleMessage)))
	s.mux.Handle("POST /handoff", bearer.RequireToken(token, http.HandlerFunc(s.handleHandoff)))
	s.mux.HandleFunc("GET /agent.json", s.handleAgentCard)
	return s
}

// Handler returns the HTTP handler for mounting.
func (s *A2AServer) Handler() http.Handler {
	return s.mux
}

// decodeJSON reads a JSON body into v. It answers bad input itself and returns false.
func decodeJSON(w http.ResponseWriter, r *http.Request, v any) bool {
	if r.Header.Get("Content-Type") != "application/json" {
		http.Error(w, "unsupported content type", http.StatusUnsupportedMediaType)
		return false
	}
	if err := json.NewDecoder(http.MaxBytesReader(w, r.Body, 4<<20)).Decode(v); err != nil {
		http.Error(w, fmt.Sprintf("decode error: %v", err), http.StatusBadRequest)
		return false
	}
	return true
}

func (s *A2AServer) handleMessage(w http.ResponseWriter, r *http.Request) {
	var msg A2AMessage
	if !decodeJSON(w, r, &msg) {
		return
	}

	response, err := s.handler.HandleMessage(r.Context(), msg)
	if err != nil {
		http.Error(w, fmt.Sprintf("handler error: %v", err), http.StatusInternalServerError)
		return
	}

	w.Header().Set("Content-Type", "application/json")
	json.NewEncoder(w).Encode(response)
}

func (s *A2AServer) handleHandoff(w http.ResponseWriter, r *http.Request) {
	var req HandoffRequest
	if !decodeJSON(w, r, &req) {
		return
	}
	if req.RequestID == "" {
		http.Error(w, "request_id is required", http.StatusBadRequest)
		return
	}

	// A repeated RequestID waits for the first run and gets the same answer.
	answer, _ := s.answers.LoadOrStore(req.RequestID, sync.OnceValues(func() (*HandoffResponse, error) {
		succeeded := false
		defer func() {
			if !succeeded { // an error or a panic: a retry may run the work again
				s.answers.Delete(req.RequestID)
			}
		}()
		resp, err := s.process(r.Context(), req)
		if err != nil {
			return nil, err
		}
		succeeded = true
		time.AfterFunc(answerTTL, func() { s.answers.Delete(req.RequestID) })
		return resp, nil
	}))
	resp, err := answer.(func() (*HandoffResponse, error))()
	if err != nil {
		http.Error(w, fmt.Sprintf("handoff error: %v", err), http.StatusInternalServerError)
		return
	}

	status := http.StatusOK
	if resp.Accepted && resp.State == TaskStateWorking {
		status = http.StatusAccepted
	}

	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(status)
	json.NewEncoder(w).Encode(resp)
}

// process applies the caller's time budget, stores its session and runs the handler.
func (s *A2AServer) process(ctx context.Context, req HandoffRequest) (*HandoffResponse, error) {
	timeout := 30 * time.Second
	if req.TimeoutMillis > 0 {
		timeout = time.Duration(min(req.TimeoutMillis, 300_000)) * time.Millisecond
	}
	// Work goes on when the connection drops, so that a retry finds the answer.
	ctx, cancel := context.WithTimeout(context.WithoutCancel(ctx), timeout)
	defer cancel()

	if len(req.SessionData) > 0 {
		state, err := s.propagator.Deserialize(req.SessionData)
		if err != nil {
			return nil, err
		}
		if _, err := s.propagator.Inject(ctx, state); err != nil {
			return nil, err
		}
	}
	return s.handler.HandleHandoff(ctx, req)
}

func (s *A2AServer) handleAgentCard(w http.ResponseWriter, r *http.Request) {
	card := s.handler.GetAgentCard()
	w.Header().Set("Content-Type", "application/json")
	json.NewEncoder(w).Encode(card)
}
