package resilience

import (
	"context"
	"errors"
	"fmt"
	"sync"
)

var ErrBulkheadQueueFull = errors.New("bulkhead queue full")

type BulkheadConfig struct {
	MaxConcurrent int
	MaxQueueSize  int
}

type Bulkhead struct {
	config BulkheadConfig
	sem    chan struct{}
	queue  chan func() error
	wg     sync.WaitGroup
}

func NewBulkhead(config BulkheadConfig) *Bulkhead {
	b := &Bulkhead{
		config: config,
		sem:    make(chan struct{}, config.MaxConcurrent),
		queue:  make(chan func() error, config.MaxQueueSize),
	}

	for i := 0; i < config.MaxConcurrent; i++ {
		b.wg.Add(1)
		go b.worker()
	}

	return b
}

func (b *Bulkhead) worker() {
	defer b.wg.Done()
	for fn := range b.queue {
		b.sem <- struct{}{}
		fn()
		<-b.sem
	}
}

func (b *Bulkhead) Execute(ctx context.Context, fn func() error) error {
	errChan := make(chan error, 1)

	select {
	case b.queue <- func() (err error) {
		defer func() {
			// A panic in a worker would stop the whole program
			if p := recover(); p != nil {
				err = fmt.Errorf("panic: %v", p)
			}
			errChan <- err
		}()
		return fn()
	}:
		select {
		case err := <-errChan:
			return err
		case <-ctx.Done():
			return ctx.Err()
		}
	case <-ctx.Done():
		return ctx.Err()
	default:
		return ErrBulkheadQueueFull
	}
}

// QueueDepth reports how much work is waiting.
func (b *Bulkhead) QueueDepth() int {
	return len(b.queue)
}

func (b *Bulkhead) Stop() {
	close(b.queue)
	b.wg.Wait()
}
