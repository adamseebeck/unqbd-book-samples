// Command devservices stands in for the alert, runbook, and health services, so you
// can try the tools on your own computer. It prints every request it receives.
package main

import (
	"encoding/json"
	"log"
	"net/http"
	"time"

	"incidentops/internal/domain"
	"incidentops/internal/tools"
)

// serve answers every request on addr with the same JSON.
func serve(addr string, answer any) {
	log.Printf("listening on http://%s", addr)
	log.Fatal(http.ListenAndServe(addr, http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		log.Printf("%s %s", r.Method, r.URL)
		w.Header().Set("Content-Type", "application/json")
		if err := json.NewEncoder(w).Encode(answer); err != nil {
			log.Printf("writing answer: %v", err)
		}
	})))
}

func main() {
	deployed := time.Now().Add(-20 * time.Minute)

	go serve("localhost:9001", tools.AlertHistoryResult{
		Alerts: []domain.Alert{{
			ID:          "alert-001",
			Fingerprint: "abc123",
			Summary:     "High latency detected",
			ServiceName: "payment-api",
			Severity:    domain.SeverityHigh,
		}},
		Count: 1,
	})
	go serve("localhost:9002", tools.Runbook{
		ServiceName: "payment-api",
		Steps:       []string{"Check the last deploy", "Roll back if errors started after it"},
		Escalation:  "payments on-call",
		LastUpdated: deployed.AddDate(0, -1, 0),
	})
	serve("localhost:9003", tools.ServiceHealthResult{
		Status:     "degraded",
		Ready:      true,
		Replicas:   3,
		Metrics:    map[string]float64{"p99_latency_ms": 2400, "error_rate": 0.07},
		LastDeploy: deployed,
	})
}
