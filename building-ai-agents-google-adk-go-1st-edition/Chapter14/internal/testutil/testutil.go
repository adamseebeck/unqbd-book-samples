// internal/testutil/testutil.go
// MockModel takes the place of Gemini in tests of a real ADK agent. The
// other mocks from this chapter are in the files next to this one.
package testutil

import (
	"context"
	"fmt"
	"iter"
	"slices"
	"strings"
	"sync"

	"google.golang.org/adk/v2/model"
	"google.golang.org/genai"
)

// MockModel returns canned responses keyed by prompt substring. It implements
// ADK's model.LLM, so llmagent.Config.Model accepts it in place of Gemini.
// Call On and FailWith before the agent runs.
type MockModel struct {
	mu        sync.Mutex
	responses map[string]string
	calls     []string
	err       error
}

func NewMockModel() *MockModel {
	return &MockModel{responses: map[string]string{}}
}

func (m *MockModel) On(promptSubstr, response string) *MockModel {
	m.responses[promptSubstr] = response
	return m
}

func (m *MockModel) FailWith(err error) *MockModel {
	m.err = err
	return m
}

// Name implements model.LLM.
func (m *MockModel) Name() string { return "mock-model" }

// Capabilities implements model.LLM. The mock has none of the optional ones.
func (m *MockModel) Capabilities() model.Capabilities { return model.Capabilities{} }

// GenerateContent implements model.LLM. The last content is the newest prompt.
func (m *MockModel) GenerateContent(ctx context.Context, req *model.LLMRequest, stream bool) iter.Seq2[*model.LLMResponse, error] {
	return func(yield func(*model.LLMResponse, error) bool) {
		var prompt string
		if n := len(req.Contents); n > 0 {
			for _, part := range req.Contents[n-1].Parts {
				prompt += part.Text
			}
		}
		text, err := m.respond(prompt)
		if err != nil {
			yield(nil, err)
			return
		}
		yield(&model.LLMResponse{Content: genai.NewContentFromText(text, genai.RoleModel)}, nil)
	}
}

func (m *MockModel) respond(prompt string) (string, error) {
	m.mu.Lock()
	defer m.mu.Unlock()
	m.calls = append(m.calls, prompt)
	if m.err != nil {
		return "", m.err
	}
	for needle, resp := range m.responses {
		if strings.Contains(prompt, needle) {
			return resp, nil
		}
	}
	return "", fmt.Errorf("no mock response registered for prompt %q", prompt)
}

func (m *MockModel) Calls() []string {
	m.mu.Lock()
	defer m.mu.Unlock()
	return slices.Clone(m.calls)
}
