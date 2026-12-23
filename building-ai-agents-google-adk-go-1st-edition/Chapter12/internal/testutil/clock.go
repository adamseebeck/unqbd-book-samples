package testutil

import (
	"sync"
	"time"
)

// MockClock provides controllable time for testing timeouts.
type MockClock struct {
	mu  sync.Mutex
	now time.Time
}

// NewMockClock initializes a mock clock at the given time.
func NewMockClock(start time.Time) *MockClock {
	return &MockClock{now: start}
}

// Now returns the current mock time.
func (m *MockClock) Now() time.Time {
	m.mu.Lock()
	defer m.mu.Unlock()
	return m.now
}

// Advance moves the clock forward by the given duration.
func (m *MockClock) Advance(d time.Duration) {
	m.mu.Lock()
	defer m.mu.Unlock()
	m.now = m.now.Add(d)
}
