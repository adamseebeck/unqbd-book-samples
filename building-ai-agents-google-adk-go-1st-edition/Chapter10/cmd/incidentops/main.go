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

func main() {
	env := config.Environment(getEnv("ENVIRONMENT", "development"))

	adkCfg := config.NewADKConfig()
	if err := adkCfg.Validate(); err != nil {
		log.Fatalf("Invalid ADK configuration: %v", err)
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
		ShutdownTimeout: 30 * time.Second,
	}

	srv, err := server.NewServer(cfg)
	if err != nil {
		log.Fatalf("Server initialization failed: %v", err)
	}
	srv.RegisterRoutes()
	mux := http.NewServeMux()
	mux.Handle("/", srv.Handler())
	if err := registerApprovals(mux); err != nil {
		log.Fatalf("Approval setup failed: %v", err)
	}

	httpServer := &http.Server{
		Addr:         ":" + cfg.Port,
		Handler:      mux,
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
	flushCtx, flushCancel := context.WithTimeout(context.Background(), 5*time.Second)
	defer flushCancel()
	if err := observability.Shutdown(flushCtx); err != nil {
		log.Printf("Tracer shutdown error: %v", err)
	}
	log.Println("Server exited")
}
