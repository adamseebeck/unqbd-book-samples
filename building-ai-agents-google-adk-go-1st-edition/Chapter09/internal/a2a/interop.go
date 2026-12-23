package a2a

import (
	"encoding/json"
	"fmt"

	"github.com/xeipuuv/gojsonschema"
)

// SchemaValidator validates JSON against schemas for interoperability.
type SchemaValidator struct {
	schemas map[string]*gojsonschema.Schema
}

// NewSchemaValidator creates an empty validator.
func NewSchemaValidator() *SchemaValidator {
	return &SchemaValidator{
		schemas: make(map[string]*gojsonschema.Schema),
	}
}

// LoadSchema registers a JSON schema for validation.
func (v *SchemaValidator) LoadSchema(name string, schemaJSON []byte) error {
	loader := gojsonschema.NewBytesLoader(schemaJSON)
	schema, err := gojsonschema.NewSchema(loader)
	if err != nil {
		return fmt.Errorf("parse schema %s: %w", name, err)
	}
	v.schemas[name] = schema
	return nil
}

// Validate checks data against a loaded schema.
func (v *SchemaValidator) Validate(schemaName string, data []byte) error {
	schema, ok := v.schemas[schemaName]
	if !ok {
		return fmt.Errorf("schema not found: %s", schemaName)
	}

	result, err := schema.Validate(gojsonschema.NewBytesLoader(data))
	if err != nil {
		return fmt.Errorf("validation error: %w", err)
	}

	if !result.Valid() {
		var errors []string
		for _, err := range result.Errors() {
			errors = append(errors, err.String())
		}
		return fmt.Errorf("validation failed: %v", errors)
	}

	return nil
}

// ValidateInterop checks that a struct serializes to valid JSON and matches a schema.
func ValidateInterop(validator *SchemaValidator, schemaName string, data interface{}) error {
	jsonData, err := json.Marshal(data)
	if err != nil {
		return fmt.Errorf("marshal failed: %w", err)
	}

	if err := validator.Validate(schemaName, jsonData); err != nil {
		return fmt.Errorf("schema validation failed: %w", err)
	}

	return nil
}
