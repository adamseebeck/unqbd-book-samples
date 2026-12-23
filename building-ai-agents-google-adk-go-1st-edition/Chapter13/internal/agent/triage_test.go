// internal/agent/triage_test.go
// Representative table-driven test: the TriageService from Chapter 6 with its
// real agents, runners, and parser. Only the two models are mocks.
package agent

import (
	"context"
	"errors"
	"net/http"
	"testing"

	"google.golang.org/adk/v2/agent/llmagent"
	"google.golang.org/adk/v2/model"
	"google.golang.org/genai"

	"incidentops/internal/domain"
	"incidentops/internal/testutil"
)

// newTestAgent builds a TriageAgent on the given model instead of Gemini.
func newTestAgent(t *testing.T, llm model.LLM) *TriageAgent {
	t.Helper()
	adkAgent, err := llmagent.New(llmagent.Config{
		Name:        "triage_agent",
		Model:       llm,
		Instruction: defaultInstruction,
	})
	if err != nil {
		t.Fatalf("creating agent: %v", err)
	}
	return &TriageAgent{agent: adkAgent}
}

func TestTriageAgent_ScenarioTable(t *testing.T) {
	const (
		prompt = "Payment processing latency" // the title of the test incident
		answer = `{"assessment":"database is slow","severity":"high","next_steps":["roll back","page on-call"]}`
	)
	quota := genai.APIError{Code: http.StatusTooManyRequests, Message: "quota exceeded"}

	cases := []struct {
		name        string
		severity    domain.Severity
		pro         *testutil.MockModel
		flash       *testutil.MockModel
		wantCalls   [2]int // of the Pro and the Flash model
		wantErrType string
	}{
		{
			name:      "high_severity_uses_flash",
			severity:  domain.SeverityHigh,
			pro:       testutil.NewMockModel(),
			flash:     testutil.NewMockModel().On(prompt, answer),
			wantCalls: [2]int{0, 1},
		},
		{
			name:      "critical_falls_back_to_flash",
			severity:  domain.SeverityCritical,
			pro:       testutil.NewMockModel().FailWith(quota),
			flash:     testutil.NewMockModel().On(prompt, answer),
			wantCalls: [2]int{1, 1},
		},
		{
			name:        "invalid_severity_is_rejected",
			severity:    domain.SeverityHigh,
			pro:         testutil.NewMockModel(),
			flash:       testutil.NewMockModel().On(prompt, `{"assessment":"database is slow","severity":"sev1","next_steps":["roll back"]}`),
			wantCalls:   [2]int{0, 1},
			wantErrType: "validation",
		},
		{
			name:        "model_error_propagates",
			severity:    domain.SeverityHigh,
			pro:         testutil.NewMockModel(),
			flash:       testutil.NewMockModel().FailWith(quota),
			wantCalls:   [2]int{0, 1},
			wantErrType: "transient",
		},
	}

	for _, tc := range cases {
		t.Run(tc.name, func(t *testing.T) {
			t.Parallel()
			composer, err := NewPromptComposer()
			if err != nil {
				t.Fatal(err)
			}
			service := &TriageService{
				proAgent:   newTestAgent(t, tc.pro),
				flashAgent: newTestAgent(t, tc.flash),
				composer:   composer,
			}

			incident, alert := testutil.SetupTestIncident()
			incident.Severity = tc.severity
			result, err := service.ExecuteTriage(context.Background(), incident, alert)

			if tc.wantErrType == "" {
				if err != nil {
					t.Fatalf("unexpected error: %v", err)
				}
				if result.Severity != "high" || len(result.NextSteps) != 2 {
					t.Errorf("unexpected result: %+v", result)
				}
			} else {
				var modelErr *ModelError
				if !errors.As(err, &modelErr) || modelErr.TypeString() != tc.wantErrType {
					t.Fatalf("expected %s error, got %v", tc.wantErrType, err)
				}
			}
			if got := [2]int{len(tc.pro.Calls()), len(tc.flash.Calls())}; got != tc.wantCalls {
				t.Errorf("model calls: got %v, want %v", got, tc.wantCalls)
			}
		})
	}
}
