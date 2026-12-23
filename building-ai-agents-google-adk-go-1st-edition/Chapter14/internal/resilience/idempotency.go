package resilience

import (
	"context"
	"database/sql"
	"errors"
	"log"
	"net/http"
	"time"
)

type IdempotencyKey string

// ErrIdempotencyClaimFailed means another request with this key is still running.
var ErrIdempotencyClaimFailed = errors.New("idempotency claim failed")

type IdempotencyStore interface {
	Claim(ctx context.Context, key IdempotencyKey, ttl time.Duration) (bool, error)
	Complete(ctx context.Context, key IdempotencyKey) error
	Release(ctx context.Context, key IdempotencyKey) error
}

type PostgresIdempotencyStore struct {
	db *sql.DB
}

func NewPostgresIdempotencyStore(db *sql.DB) *PostgresIdempotencyStore {
	return &PostgresIdempotencyStore{db: db}
}

// Claim returns true for a new or expired key and false for a completed one.
func (s *PostgresIdempotencyStore) Claim(ctx context.Context, key IdempotencyKey, ttl time.Duration) (bool, error) {
	now := time.Now().UTC()
	result, err := s.db.ExecContext(ctx,
		`INSERT INTO idempotency_keys (key, status, expires_at)
         VALUES ($1, 'processing', $2)
         ON CONFLICT (key) DO UPDATE
         SET status = 'processing', expires_at = excluded.expires_at
         WHERE idempotency_keys.expires_at < $3`,
		string(key), now.Add(ttl), now)

	if err != nil {
		return false, err
	}

	rows, err := result.RowsAffected()
	if err != nil {
		return false, err
	}

	if rows == 1 {
		return true, nil
	}

	var status string
	err = s.db.QueryRowContext(ctx,
		`SELECT status FROM idempotency_keys WHERE key = $1`, string(key)).Scan(&status)
	if errors.Is(err, sql.ErrNoRows) {
		return false, ErrIdempotencyClaimFailed // given back a moment ago: try again
	}
	if err != nil {
		return false, err
	}
	if status != "completed" {
		return false, ErrIdempotencyClaimFailed
	}
	return false, nil
}

// Release gives up a claim after a failure, so that a retry can run.
func (s *PostgresIdempotencyStore) Release(ctx context.Context, key IdempotencyKey) error {
	_, err := s.db.ExecContext(ctx,
		`DELETE FROM idempotency_keys WHERE key = $1 AND status = 'processing'`, string(key))
	return err
}

func (s *PostgresIdempotencyStore) Complete(ctx context.Context, key IdempotencyKey) error {
	_, err := s.db.ExecContext(ctx,
		`UPDATE idempotency_keys SET status = 'completed', expires_at = $2
         WHERE key = $1`,
		string(key), time.Now().UTC().Add(48*time.Hour))
	return err
}

type IdempotentHandler struct {
	store IdempotencyStore
	next  http.Handler
	ttl   time.Duration
}

func NewIdempotentHandler(store IdempotencyStore, next http.Handler) *IdempotentHandler {
	return &IdempotentHandler{
		store: store,
		next:  next,
		ttl:   5 * time.Minute,
	}
}

func (h *IdempotentHandler) ServeHTTP(w http.ResponseWriter, r *http.Request) {
	key := IdempotencyKey(r.Header.Get("Idempotency-Key"))
	if key == "" {
		h.next.ServeHTTP(w, r)
		return
	}

	claimed, err := h.store.Claim(r.Context(), key, h.ttl)
	if errors.Is(err, ErrIdempotencyClaimFailed) {
		// The first request may still fail, so ask the sender to try again
		w.Header().Set("Retry-After", "30")
		http.Error(w, "request with this key is in progress", http.StatusConflict)
		return
	}
	if err != nil {
		http.Error(w, "idempotency check failed", http.StatusInternalServerError)
		return
	}

	if !claimed {
		w.WriteHeader(http.StatusAccepted)
		return
	}

	rw := &responseRecorder{ResponseWriter: w, statusCode: http.StatusOK}
	succeeded := false
	defer func() {
		// The sender may be gone by now; the key must be updated anyway
		ctx, cancel := context.WithTimeout(context.WithoutCancel(r.Context()), 5*time.Second)
		defer cancel()
		update := h.store.Release
		if succeeded {
			update = h.store.Complete
		}
		if err := update(ctx, key); err != nil {
			log.Printf("updating idempotency key: %v", err)
		}
	}()

	h.next.ServeHTTP(rw, r)
	succeeded = rw.statusCode >= 200 && rw.statusCode < 300
}

type responseRecorder struct {
	http.ResponseWriter
	statusCode int
}

func (rr *responseRecorder) WriteHeader(code int) {
	rr.statusCode = code
	rr.ResponseWriter.WriteHeader(code)
}
