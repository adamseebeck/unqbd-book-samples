package resilience

import (
	"context"
	"errors"
	"sync"
	"time"
)

var ErrQuotaExceeded = errors.New("quota exceeded")

type QuotaConfig struct {
	RefillRate time.Duration // time to earn back one token
	BurstSize  int
	MaxTokens  int
}

func min(a, b int) int {
	if a < b {
		return a
	}
	return b
}

type TokenBucket struct {
	mu         sync.Mutex
	tokens     int
	lastRefill time.Time
	config     QuotaConfig
}

func NewTokenBucket(config QuotaConfig) *TokenBucket {
	return &TokenBucket{
		tokens:     config.BurstSize,
		lastRefill: time.Now(),
		config:     config,
	}
}

func (tb *TokenBucket) refill() {
	now := time.Now()
	elapsed := now.Sub(tb.lastRefill)
	refillTokens := int(elapsed / tb.config.RefillRate)

	if refillTokens > 0 {
		tb.tokens = min(tb.tokens+refillTokens, tb.config.MaxTokens)
		// Keep the unused fraction for the next refill
		tb.lastRefill = tb.lastRefill.Add(time.Duration(refillTokens) * tb.config.RefillRate)
	}
}

func (tb *TokenBucket) Allow(tokens int) bool {
	tb.mu.Lock()
	defer tb.mu.Unlock()

	tb.refill()

	if tb.tokens >= tokens {
		tb.tokens -= tokens
		return true
	}
	return false
}

func (tb *TokenBucket) Restore(tokens int) {
	tb.mu.Lock()
	defer tb.mu.Unlock()

	tb.tokens = min(tb.tokens+tokens, tb.config.MaxTokens)
}

// Available reports the tokens left right now.
func (tb *TokenBucket) Available() int {
	tb.mu.Lock()
	defer tb.mu.Unlock()

	tb.refill()
	return tb.tokens
}

// QuotaManager coordinates token reservation and release. TokenBucket is
// already mutex-protected, so QuotaManager holds no additional lock.
type QuotaManager struct {
	bucket *TokenBucket
}

func NewQuotaManager(config QuotaConfig) *QuotaManager {
	return &QuotaManager{
		bucket: NewTokenBucket(config),
	}
}

// Available reports the tokens left for new calls.
func (qm *QuotaManager) Available() int {
	return qm.bucket.Available()
}

// Reserve takes tokens for one model call. Call the returned function only when
// the model was never reached; tokens of a completed call stay spent.
func (qm *QuotaManager) Reserve(ctx context.Context, tokens int) (func(), error) {
	if !qm.bucket.Allow(tokens) {
		return nil, ErrQuotaExceeded
	}

	release := func() {
		qm.bucket.Restore(tokens)
	}

	return release, nil
}
