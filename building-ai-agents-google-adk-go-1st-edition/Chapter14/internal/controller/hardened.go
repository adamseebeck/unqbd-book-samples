package controller

import (
	"context"
	"encoding/json"
	"errors"
	"log"
	"net/http"
	"time"

	"google.golang.org/genai"

	"incidentops/internal/agent"
	"incidentops/internal/domain"
	"incidentops/internal/resilience"
	"incidentops/internal/server"
)

const (
	admissionTimeout = 2 * time.Second  // wait for a free slot
	modelTimeout     = 20 * time.Second // latency limit; below the server's WriteTimeout
	tokensPerTriage  = 1000             // a short alert, its instructions, and the answer
	maxAlertBytes    = 16 << 10         // 16 KB
)

// errorType turns an error into one of a few label values.
func errorType(err error) string {
	var apiErr genai.APIError
	var modelErr *agent.ModelError
	switch {
	case errors.Is(err, resilience.ErrCircuitOpen):
		return "circuit_open"
	case errors.Is(err, resilience.ErrBulkheadQueueFull):
		return "queue_full"
	case errors.Is(err, context.DeadlineExceeded):
		return "timeout"
	case errors.Is(err, context.Canceled):
		return "canceled" // the caller hung up
	case errors.As(err, &apiErr) && apiErr.Code == http.StatusTooManyRequests:
		return "quota"
	case errors.As(err, &modelErr):
		return modelErr.TypeString() // the categories from Chapter 4
	default:
		return "other"
	}
}

type HardenedIncidentController struct {
	limiter        *resilience.ConcurrencyLimiter
	quotaMgr       *resilience.QuotaManager
	circuitBreaker *resilience.ProductionCircuitBreaker
	triageBulkhead *resilience.Bulkhead
	diagBulkhead   *resilience.Bulkhead
	fallback       resilience.DegradationStrategy
	metrics        resilience.MetricsCollector
	triageSvc      *agent.TriageService
}

func NewHardenedIncidentController(
	limiter *resilience.ConcurrencyLimiter,
	quotaMgr *resilience.QuotaManager,
	cb *resilience.ProductionCircuitBreaker,
	triageBulkhead *resilience.Bulkhead,
	diagBulkhead *resilience.Bulkhead,
	fallback resilience.DegradationStrategy,
	metrics resilience.MetricsCollector,
	triageSvc *agent.TriageService,
) *HardenedIncidentController {
	return &HardenedIncidentController{
		limiter:        limiter,
		quotaMgr:       quotaMgr,
		circuitBreaker: cb,
		triageBulkhead: triageBulkhead,
		diagBulkhead:   diagBulkhead,
		fallback:       fallback,
		metrics:        metrics,
		triageSvc:      triageSvc,
	}
}

func (c *HardenedIncidentController) respondWithResult(w http.ResponseWriter, start time.Time, result domain.TriageResult) {
	resp := server.TriageResponse{
		Result:   result,
		Duration: time.Since(start).String(),
	}

	w.Header().Set("Content-Type", "application/json")
	json.NewEncoder(w).Encode(resp)
}

// degrade answers without the model.
func (c *HardenedIncidentController) degrade(ctx context.Context, w http.ResponseWriter, start time.Time, req server.TriageRequest, reason string) {
	log.Printf("fallback used: alert=%q reason=%s", req.Alert.ID, reason)
	result, err := c.fallback.Execute(ctx, req.Incident, req.Alert)
	if err != nil {
		http.Error(w, "triage unavailable", http.StatusServiceUnavailable)
		return
	}
	c.respondWithResult(w, start, result)
}

// RecordGauges is called when Prometheus reads the metrics.
func (c *HardenedIncidentController) RecordGauges(ctx context.Context) {
	c.metrics.Record(ctx, resilience.MetricRecord{
		Type:   resilience.MetricConcurrency,
		Value:  float64(c.limiter.InUse()),
		Labels: map[string]string{"pool": "triage"},
	})
	c.metrics.Record(ctx, resilience.MetricRecord{
		Type:   resilience.MetricQueueDepth,
		Value:  float64(c.triageBulkhead.QueueDepth()),
		Labels: map[string]string{"pool": "triage"},
	})
	c.metrics.Record(ctx, resilience.MetricRecord{
		Type:   resilience.MetricQuotaUsage,
		Value:  float64(c.quotaMgr.Available()),
		Labels: map[string]string{"model_variant": "all"},
	})
}

func (c *HardenedIncidentController) HandleAlert(w http.ResponseWriter, r *http.Request) {
	ctx := r.Context()
	start := time.Now()

	admissionCtx, cancel := context.WithTimeout(ctx, admissionTimeout)
	defer cancel()
	if err := c.limiter.Acquire(admissionCtx); err != nil {
		c.metrics.Record(ctx, resilience.MetricRecord{
			Type:   resilience.MetricRejection,
			Name:   "concurrency_limit_rejected",
			Value:  1,
			Labels: map[string]string{"rejection_type": "concurrency_limited"},
		})
		http.Error(w, "server overloaded", http.StatusServiceUnavailable)
		return
	}
	defer c.limiter.Release()

	var req server.TriageRequest
	body := json.NewDecoder(http.MaxBytesReader(w, r.Body, maxAlertBytes))
	if err := body.Decode(&req); err != nil {
		http.Error(w, "invalid request", http.StatusBadRequest)
		return
	}

	// A long alert costs more: count one token for every two bytes.
	tokens := max(tokensPerTriage, int(body.InputOffset())/2)
	release, err := c.quotaMgr.Reserve(ctx, tokens)
	if err != nil {
		c.metrics.Record(ctx, resilience.MetricRecord{
			Type:   resilience.MetricRejection,
			Name:   "quota_exceeded",
			Value:  1,
			Labels: map[string]string{"rejection_type": "quota_exhausted"},
		})
		c.degrade(ctx, w, start, req, "quota")
		return
	}

	modelCtx, cancelModel := context.WithTimeout(ctx, modelTimeout)
	defer cancelModel()
	results := make(chan domain.TriageResult, 1)
	err = c.circuitBreaker.Call(modelCtx, func(ctx context.Context) error {
		return c.triageBulkhead.Execute(ctx, func() error {
			result, execErr := c.triageSvc.ExecuteTriage(ctx, req.Incident, req.Alert)
			if execErr == nil {
				results <- result
			}
			return execErr
		})
	})
	if errors.Is(err, resilience.ErrCircuitOpen) || errors.Is(err, resilience.ErrBulkheadQueueFull) {
		release() // the model was not called
	}

	duration := time.Since(start).Seconds()
	status := "success"
	if err != nil {
		status = "error"
	}
	c.metrics.Record(ctx, resilience.MetricRecord{
		Type:   resilience.MetricLatency,
		Name:   "triage_duration",
		Value:  duration,
		Labels: map[string]string{"agent_type": "triage", "status": status},
	})

	if err != nil {
		reason := errorType(err)
		var modelErr *agent.ModelError
		if errors.As(err, &modelErr) {
			err = modelErr.Err // the cause, for the log only
		}
		log.Printf("triage failed: alert=%q reason=%s: %v", req.Alert.ID, reason, err)
		c.metrics.Record(ctx, resilience.MetricRecord{
			Type:   resilience.MetricError,
			Name:   "triage_failed",
			Value:  1,
			Labels: map[string]string{"error_type": reason},
		})

		switch reason {
		case "quota", "timeout", "transient", "circuit_open", "queue_full":
			c.degrade(ctx, w, start, req, reason)
		default:
			http.Error(w, "triage failed", http.StatusInternalServerError)
		}
		return
	}

	result := <-results
	c.fallback.Remember(req.Alert, result)
	c.respondWithResult(w, start, result)
}
