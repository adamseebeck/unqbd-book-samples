package main

import (
	"context"
	"fmt"
	"log"
	"net/http"
	"os"
	"os/signal"
	"syscall"
	"time"

	"incidentops/internal/adk"
	"incidentops/internal/cloud"
	"incidentops/internal/config"
	"incidentops/internal/observability"
	"incidentops/internal/server"
)

func getEnv(key, defaultVal string) string {
	if val := os.Getenv(key); val != "" {
		return val
	}
	return defaultVal
}

// traceRequests opens the span that all other spans of a request belong to.
func traceRequests(next http.Handler) http.Handler {
	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		ctx, span := observability.Tracer().Start(r.Context(), "http.request")
		defer span.End()
		next.ServeHTTP(w, r.WithContext(ctx))
	})
}

func main() {
	env := config.Environment(getEnv("ENVIRONMENT", "development"))

	adkCfg := config.NewADKConfig()
	if err := adkCfg.Validate(); err != nil {
		log.Fatalf("Invalid ADK configuration: %v", err)
	}

	// Install the one tracer provider before anything uses ADK.
	telemetryCfg := observability.TelemetryConfig{
		ServiceName:      "incidentops-copilot",
		ServiceVersion:   "1.0.0",
		Endpoint:         getEnv("OTEL_EXPORTER_OTLP_ENDPOINT", "localhost:4317"),
		Insecure:         getEnv("OTEL_INSECURE", "true") == "true",
		SamplingStrategy: observability.SamplingAlwaysOn,
	}
	if env == config.EnvironmentProduction {
		// One trace in ten, sent to Cloud Trace, and to a collector if one is named.
		telemetryCfg.SamplingStrategy = observability.SamplingProbabilistic
		telemetryCfg.SamplingRate = 0.1
		telemetryCfg.Endpoint = os.Getenv("OTEL_EXPORTER_OTLP_ENDPOINT")
		telemetryCfg.ProjectID = os.Getenv("GOOGLE_CLOUD_PROJECT")
		telemetryCfg.BatchConfig = observability.BatchConfig{MaxQueueSize: 1000, BatchTimeout: time.Second}
	}
	tp, err := observability.InitializeAdvancedTracer(context.Background(), telemetryCfg)
	if err != nil {
		log.Fatalf("Tracer initialization failed: %v", err)
	}

	ctx, cancel := context.WithTimeout(context.Background(), 5*time.Second)
	defer cancel()

	if err := adk.VerifyInstallation(ctx, adkCfg); err != nil {
		log.Fatalf("ADK verification failed: %v", err)
	}

	fmt.Printf("Starting IncidentOps Copilot in %s mode\n", env)

	cfg := server.Config{
		Port:            getEnv("PORT", "8080"),
		ReadTimeout:     10 * time.Second,
		WriteTimeout:    45 * time.Second, // must outlast the 30-second model timeout
		ShutdownTimeout: 7 * time.Second,  // Cloud Run stops the container 10 seconds after SIGTERM
	}

	mux := http.NewServeMux()
	if err := registerApprovals(mux); err != nil {
		log.Fatalf("Approval setup failed: %v", err)
	}

	// On Google Cloud, report ready only when the secrets can be read.
	var secrets cloud.SecretProvider
	var required []string
	if env == config.EnvironmentProduction {
		secrets, err = cloud.NewGCPSecretManager(context.Background(), adkCfg.ProjectID)
		if err != nil {
			log.Fatalf("Secret Manager initialization failed: %v", err)
		}
		required = []string{"postgres-database-url", "operator-tokens"}
	}
	health := cloud.NewCloudHealthHandler(secrets, 5*time.Second, required...)
	ready, err := registerHardening(mux, health.CheckReadiness)
	if err != nil {
		log.Fatalf("Hardening setup failed: %v", err)
	}

	// Health checks stay outside traceRequests, so they do not fill the traces.
	root := http.NewServeMux()
	root.Handle("/", traceRequests(mux))
	root.HandleFunc("/health/ready", ready)
	root.Handle("/metrics", mux) // not traced, like the health checks

	// The debug endpoint has its own listener, reachable from this machine only.
	debugMux := http.NewServeMux()
	debugMux.Handle("/debug/traces", server.NewTraceDebugHandler(tp))
	go func() {
		err := http.ListenAndServe("127.0.0.1:"+getEnv("DEBUG_PORT", "6060"), debugMux)
		log.Printf("Debug endpoint not available: %v", err)
	}()

	httpServer := &http.Server{
		Addr:         ":" + cfg.Port,
		Handler:      root,
		ReadTimeout:  cfg.ReadTimeout,
		WriteTimeout: cfg.WriteTimeout,
	}

	shutdownDone := make(chan struct{})
	go func() {
		defer close(shutdownDone)

		sigChan := make(chan os.Signal, 1)
		signal.Notify(sigChan, syscall.SIGINT, syscall.SIGTERM)
		<-sigChan

		shutdownCtx, shutdownCancel := context.WithTimeout(context.Background(), cfg.ShutdownTimeout)
		defer shutdownCancel()

		if err := httpServer.Shutdown(shutdownCtx); err != nil {
			log.Printf("HTTP shutdown error: %v", err)
		}
	}()

	log.Printf("Server listening on %s", httpServer.Addr)
	if err := httpServer.ListenAndServe(); err != http.ErrServerClosed {
		log.Fatalf("Server error: %v", err)
	}

	// ListenAndServe returns as soon as Shutdown starts, so wait for it to finish.
	<-shutdownDone

	// Flush buffered spans only after the last request has finished.
	flushCtx, flushCancel := context.WithTimeout(context.Background(), 2*time.Second)
	defer flushCancel()
	if err := tp.Shutdown(flushCtx); err != nil {
		log.Printf("Tracer shutdown error: %v", err)
	}
	log.Println("Server exited")
}
