package controller

import (
	"fmt"
	"net/http"
	"net/http/httptest"
	"strings"
	"testing"
	"time"

	"incidentops/internal/resilience"
)

// A long alert must cost more of the token budget than a short one, and a huge one is refused.
// Neither request may reach the model, so the controller gets none.
func TestLongAlertsAreCharged(t *testing.T) {
	quota := resilience.NewQuotaManager(resilience.QuotaConfig{RefillRate: time.Hour, BurstSize: 5000, MaxTokens: 5000})
	pool := func() *resilience.Bulkhead {
		return resilience.NewBulkhead(resilience.BulkheadConfig{MaxConcurrent: 1, MaxQueueSize: 1})
	}
	c := NewHardenedIncidentController(
		resilience.NewConcurrencyLimiter(1),
		quota,
		resilience.NewProductionCircuitBreaker(resilience.CircuitBreakerConfig{FailureThreshold: 1, Timeout: time.Minute, HalfOpenMaxCalls: 1}),
		pool(), pool(),
		resilience.NewCachedHeuristicFallback(time.Minute),
		resilience.NewPrometheusCollector(),
		nil,
	)
	for size, want := range map[int]int{12_000: http.StatusOK, 20_000: http.StatusBadRequest} {
		body := fmt.Sprintf(`{"incident":{"id":"INC-1"},"alert":{"id":"alert-1","summary":%q}}`, strings.Repeat("x", size))
		w := httptest.NewRecorder()
		c.HandleAlert(w, httptest.NewRequest(http.MethodPost, "/api/v1/alerts", strings.NewReader(body)))
		if w.Code != want || quota.Available() != 5000 {
			t.Errorf("%d bytes: got %d with %d tokens left, want %d with 5000", size, w.Code, quota.Available(), want)
		}
	}
}
