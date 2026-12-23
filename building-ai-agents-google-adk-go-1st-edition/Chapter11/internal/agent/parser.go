package agent

import (
	"encoding/json"
	"fmt"
	"strings"

	"incidentops/internal/domain"
)

// StructuredParser validates and transforms model outputs.
type StructuredParser struct{}

// NewStructuredParser initializes a parser with the triage schema.
func NewStructuredParser() *StructuredParser {
	return &StructuredParser{}
}

// Parse validates raw JSON against the schema and returns a typed result.
func (p *StructuredParser) Parse(raw []byte) (domain.TriageResult, error) {
	var result domain.TriageResult

	if len(raw) == 0 {
		return result, &ValidationError{
			Message: "empty response from model",
			Field:   "raw",
		}
	}

	var intermediate TriageSchema
	if err := json.Unmarshal(raw, &intermediate); err != nil {
		return result, &ValidationError{
			Message: fmt.Sprintf("invalid JSON: %v", err),
			Field:   "json",
		}
	}

	if err := p.validate(intermediate); err != nil {
		return result, err
	}

	result.Assessment = intermediate.Assessment
	result.Severity = intermediate.Severity
	result.NextSteps = intermediate.NextSteps

	return result, nil
}

func (p *StructuredParser) validate(s TriageSchema) error {
	if strings.TrimSpace(s.Assessment) == "" {
		return &ValidationError{
			Message: "assessment cannot be empty",
			Field:   "assessment",
		}
	}

	validSeverities := map[string]bool{
		"critical": true,
		"high":     true,
		"medium":   true,
		"low":      true,
	}
	if !validSeverities[s.Severity] {
		return &ValidationError{
			Message: "severity must be critical, high, medium, or low",
			Field:   "severity",
		}
	}

	if len(s.NextSteps) == 0 {
		return &ValidationError{
			Message: "at least one next step required",
			Field:   "next_steps",
		}
	}

	for i, step := range s.NextSteps {
		if strings.TrimSpace(step) == "" {
			return &ValidationError{
				Message: fmt.Sprintf("empty step at index %d", i),
				Field:   "next_steps",
			}
		}
	}

	return nil
}
