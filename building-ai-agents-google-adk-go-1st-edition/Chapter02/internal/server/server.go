package server

import (
	"encoding/json"
	"log"
	"net/http"
	"time"

	"incidentops/internal/domain"
)

type Server struct {
	config Config
	mux    *http.ServeMux
}

func NewServer(cfg Config) *Server {
	return &Server{
		config: cfg,
		mux:    http.NewServeMux(),
	}
}

func (s *Server) HandleAlert(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodPost {
		http.Error(w, "Method not allowed", http.StatusMethodNotAllowed)
		return
	}

	var alert domain.Alert
	if err := json.NewDecoder(r.Body).Decode(&alert); err != nil {
		http.Error(w, "Invalid alert payload", http.StatusBadRequest)
		return
	}

	incident := domain.Incident{
		ID:              alert.Fingerprint,
		Severity:        alert.Severity,
		Status:          domain.StatusOpen,
		AffectedService: alert.ServiceName,
		Title:           alert.Summary,
		CreatedAt:       time.Now(),
	}

	log.Printf("Created incident %s for service %s from alert %s",
		incident.ID, incident.AffectedService, alert.Fingerprint)

	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(http.StatusAccepted)
	json.NewEncoder(w).Encode(map[string]string{
		"status":   "received",
		"incident": incident.ID,
	})
}

func (s *Server) RegisterRoutes() {
	s.mux.HandleFunc("/api/v1/alerts", s.HandleAlert)
}

func (s *Server) Handler() http.Handler {
	return s.mux
}
