package resilience

import (
	"context"
	"errors"
	"fmt"
	"net/http"
	"testing"
	"time"

	"google.golang.org/genai"
)

func TestBreakerCountsOnlyFailuresOfTheModel(t *testing.T) {
	for _, tc := range []struct {
		name string
		err  error
		open bool
	}{
		{"model overloaded", genai.APIError{Code: http.StatusServiceUnavailable}, true},
		{"alert refused by the model", genai.APIError{Code: http.StatusBadRequest}, false},
		{"wrong API key", genai.APIError{Code: http.StatusBadRequest, Message: "API key not valid. Please pass a valid API key."}, true},
		{"caller hung up", context.Canceled, false},
		{"too many requests waiting", ErrBulkheadQueueFull, false},
	} {
		t.Run(tc.name, func(t *testing.T) {
			breaker := NewProductionCircuitBreaker(CircuitBreakerConfig{FailureThreshold: 2, Timeout: time.Minute, HalfOpenMaxCalls: 1})
			for range 3 {
				breaker.Call(context.Background(), func(context.Context) error { return fmt.Errorf("triage: %w", tc.err) })
			}
			err := breaker.Call(context.Background(), func(context.Context) error { return nil })
			if errors.Is(err, ErrCircuitOpen) != tc.open {
				t.Errorf("circuit open: %t, want %t", !tc.open, tc.open)
			}
		})
	}
}
