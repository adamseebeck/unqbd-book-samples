package resilience

import (
	"context"
)

type ConcurrencyLimiter struct {
	sem chan struct{}
}

func NewConcurrencyLimiter(max int) *ConcurrencyLimiter {
	return &ConcurrencyLimiter{
		sem: make(chan struct{}, max),
	}
}

func (cl *ConcurrencyLimiter) Acquire(ctx context.Context) error {
	select {
	case cl.sem <- struct{}{}:
		return nil
	case <-ctx.Done():
		return ctx.Err()
	}
}

func (cl *ConcurrencyLimiter) Release() {
	select {
	case <-cl.sem:
	default:
	}
}

// InUse reports how many slots are taken.
func (cl *ConcurrencyLimiter) InUse() int {
	return len(cl.sem)
}
