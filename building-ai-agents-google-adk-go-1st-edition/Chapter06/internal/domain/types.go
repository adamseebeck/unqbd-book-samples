package domain

import "time"

type Severity int

const (
	SeverityUnknown Severity = iota
	SeverityLow
	SeverityMedium
	SeverityHigh
	SeverityCritical
)

// String returns the severity name so prompts and logs show "critical", not 4.
func (s Severity) String() string {
	switch s {
	case SeverityLow:
		return "low"
	case SeverityMedium:
		return "medium"
	case SeverityHigh:
		return "high"
	case SeverityCritical:
		return "critical"
	default:
		return "unknown"
	}
}

type Status int

const (
	StatusOpen Status = iota
	StatusInProgress
	StatusResolved
	StatusClosed
)

type Incident struct {
	ID              string    `json:"id"`
	Severity        Severity  `json:"severity"`
	Status          Status    `json:"status"`
	AffectedService string    `json:"affected_service"`
	Title           string    `json:"title"`
	CreatedAt       time.Time `json:"created_at"`
	Owner           string    `json:"owner"`
}

type Alert struct {
	ID          string            `json:"id"`
	Source      string            `json:"source"`
	Fingerprint string            `json:"fingerprint"`
	Summary     string            `json:"summary"`
	Labels      map[string]string `json:"labels"`
	Severity    Severity          `json:"severity"`
	ServiceName string            `json:"service_name"`
}

type Service struct {
	Name        string            `json:"name"`
	Namespace   string            `json:"namespace"`
	Version     string            `json:"version"`
	Labels      map[string]string `json:"labels"`
	HealthCheck string            `json:"health_check"`
}

// TriageResult represents structured model output.
type TriageResult struct {
	Assessment string   `json:"assessment"`
	Severity   string   `json:"severity"`
	NextSteps  []string `json:"next_steps"`
}
