package testutil

import (
	"context"
	"os"
	"path/filepath"
	"sync"
	"testing"

	"incidentops/internal/domain"
)

// MockModelRunner provides deterministic model responses for testing.
type MockModelRunner struct {
	Response domain.TriageResult
	Err      error
	mu       sync.Mutex
	Calls    []string
}

// NewMockModelRunner creates a mock runner with predetermined behavior.
func NewMockModelRunner(resp domain.TriageResult, err error) *MockModelRunner {
	return &MockModelRunner{
		Response: resp,
		Err:      err,
	}
}

// Run returns the configured response and records the prompt.
func (m *MockModelRunner) Run(ctx context.Context, prompt string) (domain.TriageResult, error) {
	m.mu.Lock()
	defer m.mu.Unlock()
	m.Calls = append(m.Calls, prompt)
	return m.Response, m.Err
}

// GoldenFileValidator compares actual outputs against stored expectations.
type GoldenFileValidator struct {
	basePath string
}

// NewGoldenFileValidator initializes a validator for the given directory.
func NewGoldenFileValidator(basePath string) *GoldenFileValidator {
	return &GoldenFileValidator{basePath: basePath}
}

// Assert compares actual against the golden file content.
func (g *GoldenFileValidator) Assert(t *testing.T, name string, actual []byte) {
	t.Helper()
	path := filepath.Join(g.basePath, name+".golden")

	if os.Getenv("UPDATE_GOLDEN") == "true" {
		if err := os.MkdirAll(g.basePath, 0755); err != nil {
			t.Fatalf("failed to create golden directory: %v", err)
		}
		if err := os.WriteFile(path, actual, 0644); err != nil {
			t.Fatalf("failed to update golden file: %v", err)
		}
		return
	}

	expected, err := os.ReadFile(path)
	if err != nil {
		t.Fatalf("failed to read golden file %s: %v", path, err)
	}

	if string(expected) != string(actual) {
		t.Errorf("golden mismatch:\nexpected:\n%s\nactual:\n%s", expected, actual)
	}
}
