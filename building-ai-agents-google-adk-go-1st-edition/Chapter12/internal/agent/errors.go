package agent

import (
	"context"
	"errors"
	"fmt"
	"net"
	"net/http"

	"google.golang.org/genai"
)

// ModelErrorType categorizes failures for handling decisions.
type ModelErrorType int

const (
	ErrorTypeTransient ModelErrorType = iota
	ErrorTypeValidation
	ErrorTypeContext
	ErrorTypeUnknown
)

// ValidationError indicates schema or format violations.
type ValidationError struct {
	Message string
	Field   string
}

func (e *ValidationError) Error() string {
	return fmt.Sprintf("validation failed on field %s: %s", e.Field, e.Message)
}

// ModelError wraps classified errors with retry hints.
type ModelError struct {
	Type    ModelErrorType
	Message string
	Err     error
}

func (e *ModelError) Error() string {
	return fmt.Sprintf("%s: %s", e.TypeString(), e.Message)
}

func (e *ModelError) Unwrap() error {
	return e.Err
}

func (e *ModelError) TypeString() string {
	switch e.Type {
	case ErrorTypeTransient:
		return "transient"
	case ErrorTypeValidation:
		return "validation"
	case ErrorTypeContext:
		return "context"
	default:
		return "unknown"
	}
}

// classifyModelError determines the error category for handling decisions.
func classifyModelError(err error) *ModelError {
	if err == nil {
		return nil
	}

	if errors.Is(err, context.Canceled) || errors.Is(err, context.DeadlineExceeded) {
		return &ModelError{
			Type:    ErrorTypeContext,
			Message: "request context cancelled or timed out",
			Err:     err,
		}
	}

	var validationErr *ValidationError
	if errors.As(err, &validationErr) {
		return &ModelError{
			Type:    ErrorTypeValidation,
			Message: validationErr.Message,
			Err:     err,
		}
	}

	if isTransientError(err) {
		return &ModelError{
			Type:    ErrorTypeTransient,
			Message: "transient model failure",
			Err:     err,
		}
	}

	return &ModelError{
		Type:    ErrorTypeUnknown,
		Message: "unexpected error during model execution",
		Err:     err,
	}
}

func isTransientError(err error) bool {
	// The Gemini API answered with an error: decide by its status code.
	var apiErr genai.APIError
	if errors.As(err, &apiErr) {
		return apiErr.Code == http.StatusTooManyRequests || apiErr.Code >= 500
	}

	// No answer arrived: the connection failed or was cut off.
	var netErr net.Error
	return errors.As(err, &netErr)
}
