package config

import (
	"fmt"
	"strings"
)

// FieldError represents a validation failure for a specific configuration field.
type FieldError struct {
	Field   string      // Dot-notation path to the field
	Message string      // Human-readable error description
	Value   interface{} // The invalid value, if relevant
}

// Error implements the error interface.
func (fe FieldError) Error() string {
	return fmt.Sprintf("field %s: %s", fe.Field, fe.Message)
}

// ConfigValidationError aggregates multiple field errors for a single configuration.
type ConfigValidationError struct {
	AgentName string       // Name of the agent being validated
	Errors    []FieldError // Collection of validation failures
}

// Error implements the error interface.
func (cve ConfigValidationError) Error() string {
	var parts []string
	for _, e := range cve.Errors {
		parts = append(parts, e.Error())
	}
	return fmt.Sprintf("validation failed for agent %s: %s", cve.AgentName, strings.Join(parts, "; "))
}

// Add appends a field error to the collection.
func (cve *ConfigValidationError) Add(field, message string, value interface{}) {
	cve.Errors = append(cve.Errors, FieldError{
		Field:   field,
		Message: message,
		Value:   value,
	})
}

// HasErrors returns true if any validation errors exist.
func (cve ConfigValidationError) HasErrors() bool {
	return len(cve.Errors) > 0
}
