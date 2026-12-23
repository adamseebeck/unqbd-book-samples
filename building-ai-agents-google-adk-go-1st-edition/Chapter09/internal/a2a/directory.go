package a2a

import (
	"context"
	"fmt"
	"sync"
	"time"
)

// AgentID uniquely identifies an agent in the system.
type AgentID string

// Capability describes a specific skill or function an agent provides.
type Capability struct {
	Name        string                 `json:"name"`
	Description string                 `json:"description"`
	Parameters  map[string]interface{} `json:"parameters,omitempty"`
}

// AgentCard exposes metadata about an agent for discovery.
type AgentCard struct {
	ID           AgentID      `json:"id"`
	Name         string       `json:"name"`
	Description  string       `json:"description"`
	Endpoint     string       `json:"endpoint"`
	Capabilities []Capability `json:"capabilities"`
	ContentTypes []string     `json:"content_types"`
	UpdatedAt    time.Time    `json:"updated_at"`
}

// AgentDirectory provides lookup services for agent discovery.
type AgentDirectory interface {
	Lookup(ctx context.Context, id AgentID) (*AgentCard, error)
	FindByCapability(ctx context.Context, cap string) ([]AgentCard, error)
	Register(ctx context.Context, card AgentCard) error
}

// InMemoryAgentDirectory implements AgentDirectory for development and testing.
type InMemoryAgentDirectory struct {
	mu     sync.RWMutex
	agents map[AgentID]AgentCard
}

// NewInMemoryAgentDirectory creates an empty directory.
func NewInMemoryAgentDirectory() *InMemoryAgentDirectory {
	return &InMemoryAgentDirectory{
		agents: make(map[AgentID]AgentCard),
	}
}

// Lookup retrieves an agent card by ID.
func (d *InMemoryAgentDirectory) Lookup(ctx context.Context, id AgentID) (*AgentCard, error) {
	d.mu.RLock()
	defer d.mu.RUnlock()

	card, ok := d.agents[id]
	if !ok {
		return nil, fmt.Errorf("agent not found: %s", id)
	}
	return &card, nil
}

// FindByCapability returns agents supporting a specific capability.
func (d *InMemoryAgentDirectory) FindByCapability(ctx context.Context, cap string) ([]AgentCard, error) {
	d.mu.RLock()
	defer d.mu.RUnlock()

	var matches []AgentCard
	for _, card := range d.agents {
		for _, c := range card.Capabilities {
			if c.Name == cap {
				matches = append(matches, card)
				break
			}
		}
	}
	return matches, nil
}

// Register adds or updates an agent card.
func (d *InMemoryAgentDirectory) Register(ctx context.Context, card AgentCard) error {
	d.mu.Lock()
	defer d.mu.Unlock()

	card.UpdatedAt = time.Now().UTC()
	d.agents[card.ID] = card
	return nil
}
