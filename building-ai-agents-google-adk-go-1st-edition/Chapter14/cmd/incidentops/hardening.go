package main

import (
	"context"
	"database/sql"
	"errors"
	"fmt"
	"log"
	"net/http"
	"os"
	"time"

	"github.com/lib/pq"

	"incidentops/internal/config"
	"incidentops/internal/controller"
	"incidentops/internal/resilience"
	"incidentops/internal/server"
)

// registerHardening puts the alert route behind all resilience layers and
// returns the readiness handler. cloudReady is the check from Chapter 13.
func registerHardening(mux *http.ServeMux, cloudReady http.HandlerFunc) (http.HandlerFunc, error) {
	databaseURL := os.Getenv("DATABASE_URL")
	if databaseURL == "" {
		return nil, errors.New("DATABASE_URL is required to recognize repeated alerts")
	}
	connector, err := pq.NewConnector(databaseURL)
	if err != nil {
		return nil, errors.New("DATABASE_URL is not valid") // the cause may repeat the password
	}
	db := sql.OpenDB(connector)

	ctx, cancel := context.WithTimeout(context.Background(), 10*time.Second)
	defer cancel()
	triageSvc, err := server.InitializeADKFromConfig(ctx, config.NewADKConfig())
	if err != nil {
		return nil, fmt.Errorf("initializing triage service: %w", err)
	}

	breaker := resilience.NewProductionCircuitBreaker(resilience.CircuitBreakerConfig{
		FailureThreshold: 5,
		Timeout:          30 * time.Second,
		HalfOpenMaxCalls: 3,
	})
	metrics := resilience.NewPrometheusCollector()
	hardened := controller.NewHardenedIncidentController(
		resilience.NewConcurrencyLimiter(50),
		resilience.NewQuotaManager(resilience.QuotaConfig{
			RefillRate: time.Millisecond, // 60,000 tokens, or 60 short alerts, a minute
			BurstSize:  10000,
			MaxTokens:  10000,
		}),
		breaker,
		resilience.NewBulkhead(resilience.BulkheadConfig{MaxConcurrent: 20, MaxQueueSize: 20}),
		resilience.NewBulkhead(resilience.BulkheadConfig{MaxConcurrent: 10, MaxQueueSize: 10}),
		resilience.NewCachedHeuristicFallback(5*time.Minute),
		metrics,
		triageSvc,
	)

	store := resilience.NewPostgresIdempotencyStore(db)
	mux.Handle("/api/v1/alerts", resilience.NewIdempotentHandler(store, http.HandlerFunc(hardened.HandleAlert)))
	mux.HandleFunc("/metrics", func(w http.ResponseWriter, r *http.Request) {
		hardened.RecordGauges(r.Context())
		metrics.Handler().ServeHTTP(w, r)
	})
	return readiness(db, breaker, cloudReady), nil
}

// readiness fails without the database. An open circuit breaker is only
// reported: the instance still answers with the fallback, and the breaker needs
// traffic to find out that the model is back.
func readiness(db *sql.DB, breaker *resilience.ProductionCircuitBreaker, cloudReady http.HandlerFunc) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		ctx, cancel := context.WithTimeout(r.Context(), 2*time.Second)
		defer cancel()

		w.Header().Set("Content-Type", "application/json")
		if err := db.PingContext(ctx); err != nil {
			log.Printf("not ready: %v", err)
			w.WriteHeader(http.StatusServiceUnavailable)
			fmt.Fprintln(w, `{"status":"not_ready","reason":"database_unavailable"}`)
			return
		}
		if breaker.State() == resilience.StateOpen {
			fmt.Fprintln(w, `{"status":"degraded","reason":"circuit_open"}`)
			return
		}
		cloudReady(w, r)
	}
}
