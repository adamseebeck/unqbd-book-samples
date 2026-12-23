package a2a

import (
	"context"
	"crypto/rand"
	"encoding/hex"
	"encoding/json"
	"fmt"
	"maps"
	"sync"
	"time"
)

// generateID creates a random identifier with the given prefix.
func generateID(prefix string) string {
	bytes := make([]byte, 8)
	if _, err := rand.Read(bytes); err != nil {
		return fmt.Sprintf("%s_%d", prefix, time.Now().UnixNano())
	}
	return fmt.Sprintf("%s_%s", prefix, hex.EncodeToString(bytes))
}

// MessageTurn represents a single exchange in conversation history.
type MessageTurn struct {
	Role      string            `json:"role"`
	Content   string            `json:"content"`
	Timestamp time.Time         `json:"timestamp"`
	Metadata  map[string]string `json:"metadata,omitempty"`
}

// SessionState captures serializable session data.
type SessionState struct {
	ID             string                 `json:"id"`
	ConversationID string                 `json:"conversation_id"`
	History        []MessageTurn          `json:"history"`
	WorkingMemory  map[string]interface{} `json:"working_memory"`
	CreatedAt      time.Time              `json:"created_at"`
	ExpiresAt      *time.Time             `json:"expires_at,omitempty"`
}

// SessionPropagator extracts and injects session state.
type SessionPropagator interface {
	Extract(ctx context.Context, sessionID string) (*SessionState, error)
	Inject(ctx context.Context, state *SessionState) (string, error)
	Serialize(state *SessionState) ([]byte, error)
	Deserialize(data []byte) (*SessionState, error)
}

// DefaultSessionPropagator implements SessionPropagator using JSON serialization.
type DefaultSessionPropagator struct {
	mu    sync.RWMutex
	store map[string]*SessionState
}

// NewDefaultSessionPropagator creates a propagator with in-memory storage.
func NewDefaultSessionPropagator() *DefaultSessionPropagator {
	return &DefaultSessionPropagator{
		store: make(map[string]*SessionState),
	}
}

// Extract retrieves session state by ID.
func (p *DefaultSessionPropagator) Extract(ctx context.Context, sessionID string) (*SessionState, error) {
	p.mu.RLock()
	defer p.mu.RUnlock()

	state, ok := p.store[sessionID]
	if !ok || time.Now().After(*state.ExpiresAt) {
		return nil, fmt.Errorf("session not found: %s", sessionID)
	}
	return state, nil
}

// Inject stores session state and returns a reference ID.
func (p *DefaultSessionPropagator) Inject(ctx context.Context, state *SessionState) (string, error) {
	p.mu.Lock()
	defer p.mu.Unlock()

	if state.ID == "" {
		state.ID = generateID("sess")
	}
	now := time.Now()
	if limit := now.Add(time.Hour); state.ExpiresAt == nil || state.ExpiresAt.After(limit) {
		state.ExpiresAt = &limit
	}
	maps.DeleteFunc(p.store, func(_ string, old *SessionState) bool { return now.After(*old.ExpiresAt) })
	p.store[state.ID] = state
	return state.ID, nil
}

// Serialize converts state to bytes.
func (p *DefaultSessionPropagator) Serialize(state *SessionState) ([]byte, error) {
	return json.Marshal(state)
}

// Deserialize parses state from bytes.
func (p *DefaultSessionPropagator) Deserialize(data []byte) (*SessionState, error) {
	var state SessionState
	if err := json.Unmarshal(data, &state); err != nil {
		return nil, fmt.Errorf("deserialize session: %w", err)
	}
	return &state, nil
}
