package cloud

import (
	"context"
	"encoding/json"
	"log"
	"net/http"
	"sync/atomic"
	"time"
)

// CloudHealthHandler provides HTTP health endpoints for cloud platforms.
type CloudHealthHandler struct {
	secrets  SecretProvider
	required []string // secret IDs
	timeout  time.Duration
	verified atomic.Bool
}

// NewCloudHealthHandler creates a health handler with secret verification.
func NewCloudHealthHandler(secrets SecretProvider, timeout time.Duration, required ...string) *CloudHealthHandler {
	if timeout == 0 {
		timeout = 5 * time.Second
	}
	return &CloudHealthHandler{
		secrets:  secrets,
		required: required,
		timeout:  timeout,
	}
}

// CheckReadiness verifies critical secrets are accessible before reporting ready.
// After the first success it stops asking, so probes do not call Secret Manager.
func (h *CloudHealthHandler) CheckReadiness(w http.ResponseWriter, r *http.Request) {
	w.Header().Set("Content-Type", "application/json")
	if !h.verified.Load() {
		ctx, cancel := context.WithTimeout(r.Context(), h.timeout)
		defer cancel()

		for _, secretID := range h.required {
			if _, err := h.secrets.FetchSecret(ctx, secretID); err != nil {
				log.Printf("not ready: %v", err)
				w.WriteHeader(http.StatusServiceUnavailable)
				json.NewEncoder(w).Encode(map[string]string{
					"status": "not_ready",
					"reason": "secret_access_failed",
				})
				return
			}
		}
		h.verified.Store(true)
	}

	json.NewEncoder(w).Encode(map[string]string{"status": "ready"})
}
