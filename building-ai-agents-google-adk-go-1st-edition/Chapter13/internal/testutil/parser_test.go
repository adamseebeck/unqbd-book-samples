package testutil

import (
	"context"
	"encoding/json"
	"strings"
	"testing"

	"incidentops/internal/agent"
	"incidentops/internal/domain"
)

// TestStructuredParserWithMock validates output parsing without API calls.
func TestStructuredParserWithMock(t *testing.T) {
	parser := agent.NewStructuredParser()

	tests := []struct {
		name    string
		input   string
		wantErr bool
		errMsg  string
	}{
		{
			name:    "valid_critical_severity",
			input:   `{"assessment":"High CPU usage detected","severity":"critical","next_steps":["Scale replicas","Check logs"]}`,
			wantErr: false,
		},
		{
			name:    "missing_assessment_field",
			input:   `{"severity":"high","next_steps":[]}`,
			wantErr: true,
			errMsg:  "assessment",
		},
		{
			name:    "invalid_severity_value",
			input:   `{"assessment":"Test","severity":"unknown","next_steps":[]}`,
			wantErr: true,
			errMsg:  "severity",
		},
		{
			name:    "malformed_json",
			input:   `{"assessment":"Test","severity":"high",}`,
			wantErr: true,
			errMsg:  "json",
		},
	}

	for _, tc := range tests {
		t.Run(tc.name, func(t *testing.T) {
			result, err := parser.Parse([]byte(tc.input))

			if tc.wantErr {
				if err == nil {
					t.Fatalf("expected error containing %q, got nil", tc.errMsg)
				}
				if tc.errMsg != "" && !strings.Contains(err.Error(), tc.errMsg) {
					t.Errorf("error %q does not contain %q", err.Error(), tc.errMsg)
				}
				return
			}

			if err != nil {
				t.Fatalf("unexpected parse error: %v", err)
			}

			if result.Severity == "" {
				t.Error("expected non-empty severity in parsed result")
			}
		})
	}
}

// TestAgentRunnerWithMock checks that the canned answer is one that the real
// parser accepts, so the mock never returns what the agent could not.
func TestAgentRunnerWithMock(t *testing.T) {
	mockRunner := NewMockModelRunner(domain.TriageResult{
		Assessment: "Database connection pool exhausted",
		Severity:   "critical",
		NextSteps:  []string{"Restart connection pool", "Scale database"},
	}, nil)

	result, err := mockRunner.Run(context.Background(), "test prompt")
	if err != nil {
		t.Fatalf("unexpected error: %v", err)
	}

	raw, err := json.Marshal(result)
	if err != nil {
		t.Fatal(err)
	}
	parsed, err := agent.NewStructuredParser().Parse(raw)
	if err != nil {
		t.Fatalf("the parser refuses the canned answer: %v", err)
	}

	if parsed.Severity != "critical" {
		t.Errorf("expected severity critical, got %s", parsed.Severity)
	}

	if len(mockRunner.Calls) != 1 {
		t.Errorf("expected 1 call, got %d", len(mockRunner.Calls))
	}
}
