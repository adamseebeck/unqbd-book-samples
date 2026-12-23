package resilience

import (
	"context"
	"errors"
	"net/http"
	"strings"
	"sync"
	"time"

	"google.golang.org/genai"
)

type CircuitState int

const (
	StateClosed CircuitState = iota
	StateOpen
	StateHalfOpen
)

var ErrCircuitOpen = errors.New("circuit breaker open")

type CircuitBreakerConfig struct {
	FailureThreshold int
	Timeout          time.Duration
	HalfOpenMaxCalls int
}

type ProductionCircuitBreaker struct {
	config        CircuitBreakerConfig
	state         CircuitState
	failures      int
	lastFailure   time.Time
	halfOpenCalls int
	mu            sync.RWMutex
}

func NewProductionCircuitBreaker(config CircuitBreakerConfig) *ProductionCircuitBreaker {
	return &ProductionCircuitBreaker{
		config: config,
		state:  StateClosed,
	}
}

func (cb *ProductionCircuitBreaker) Call(ctx context.Context, fn func(context.Context) error) error {
	if !cb.allow() {
		return ErrCircuitOpen
	}

	err := fn(ctx)
	cb.recordResult(err)
	return err
}

func (cb *ProductionCircuitBreaker) allow() bool {
	// One lock for check and change, so that only HalfOpenMaxCalls get through
	cb.mu.Lock()
	defer cb.mu.Unlock()

	if cb.state == StateOpen {
		if time.Since(cb.lastFailure) <= cb.config.Timeout {
			return false
		}
		cb.state = StateHalfOpen
		cb.halfOpenCalls = 0
	}
	if cb.state == StateHalfOpen {
		if cb.halfOpenCalls >= cb.config.HalfOpenMaxCalls {
			return false
		}
		cb.halfOpenCalls++
	}
	return true
}

func (cb *ProductionCircuitBreaker) recordResult(err error) {
	cb.mu.Lock()
	defer cb.mu.Unlock()

	if cb.state == StateOpen {
		return // late result of a call from before the breaker opened
	}
	if cb.state == StateHalfOpen && cb.halfOpenCalls > 0 {
		cb.halfOpenCalls--
	}
	if errors.Is(err, context.Canceled) || errors.Is(err, ErrBulkheadQueueFull) {
		return // the caller left or we are busy: this says nothing about the model
	}
	var apiErr genai.APIError
	if errors.As(err, &apiErr) && apiErr.Code == http.StatusBadRequest && !strings.Contains(apiErr.Message, "API key") {
		return // the model refused this one alert, so it is up
	}

	if err == nil {
		cb.state = StateClosed
		cb.failures = 0
		return
	}

	cb.failures++
	if cb.state == StateHalfOpen || cb.failures >= cb.config.FailureThreshold {
		cb.state = StateOpen
		cb.lastFailure = time.Now()
	}
}

func (cb *ProductionCircuitBreaker) State() CircuitState {
	cb.mu.RLock()
	defer cb.mu.RUnlock()
	return cb.state
}
