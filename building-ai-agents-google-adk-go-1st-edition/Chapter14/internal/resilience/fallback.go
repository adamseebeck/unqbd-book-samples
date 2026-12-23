package resilience

import (
	"context"
	"strings"
	"sync"
	"time"

	"incidentops/internal/domain"
)

type DegradationStrategy interface {
	Remember(alert domain.Alert, result domain.TriageResult)
	Execute(ctx context.Context, inc domain.Incident, alert domain.Alert) (domain.TriageResult, error)
}

const maxCachedResults = 1000

type cachedResult struct {
	result  domain.TriageResult
	expires time.Time
}

type CachedHeuristicFallback struct {
	cache map[string]cachedResult
	mu    sync.RWMutex
	ttl   time.Duration
}

func NewCachedHeuristicFallback(ttl time.Duration) *CachedHeuristicFallback {
	return &CachedHeuristicFallback{
		cache: make(map[string]cachedResult),
		ttl:   ttl,
	}
}

func cacheKey(alert domain.Alert) string {
	return alert.ServiceName + "|" + alert.Severity.String() + "|" + alert.Summary
}

// Remember stores a result from the model, to be reused if the same alert
// arrives while the model is unavailable.
func (c *CachedHeuristicFallback) Remember(alert domain.Alert, result domain.TriageResult) {
	c.mu.Lock()
	defer c.mu.Unlock()
	if len(c.cache) >= maxCachedResults {
		clear(c.cache)
	}
	c.cache[cacheKey(alert)] = cachedResult{result: result, expires: time.Now().Add(c.ttl)}
}

func (c *CachedHeuristicFallback) Execute(ctx context.Context, inc domain.Incident, alert domain.Alert) (domain.TriageResult, error) {
	c.mu.RLock()
	cached, ok := c.cache[cacheKey(alert)]
	c.mu.RUnlock()
	if ok && time.Now().Before(cached.expires) {
		return cached.result, nil
	}

	// Keep the severity of the alert; raise it when the text reports errors
	severity := alert.Severity
	if severity == domain.SeverityUnknown {
		severity = domain.SeverityMedium
	}
	summary := strings.ToLower(alert.Summary)
	if severity < domain.SeverityHigh && (strings.Contains(summary, "error") || strings.Contains(summary, "failed")) {
		severity = domain.SeverityHigh
	}

	return domain.TriageResult{
		Assessment: "heuristic classification: the model is unavailable",
		Severity:   severity.String(),
		NextSteps:  []string{"check service health", "review recent deployments"},
	}, nil
}

type StaticFallback struct {
	result domain.TriageResult
}

func NewStaticFallback(result domain.TriageResult) *StaticFallback {
	return &StaticFallback{result: result}
}

func (s *StaticFallback) Remember(domain.Alert, domain.TriageResult) {}

func (s *StaticFallback) Execute(ctx context.Context, inc domain.Incident, alert domain.Alert) (domain.TriageResult, error) {
	return s.result, nil
}
