package resilience

import (
	"context"
	"net/http"
	"time"

	"github.com/prometheus/client_golang/prometheus"
	"github.com/prometheus/client_golang/prometheus/promhttp"
)

type MetricType int

const (
	MetricLatency MetricType = iota
	MetricError
	MetricQuotaUsage
	MetricConcurrency
	MetricQueueDepth
	MetricRejection
)

type MetricRecord struct {
	Name      string
	Value     float64
	Labels    map[string]string
	Timestamp time.Time
	Type      MetricType
}

type MetricsCollector interface {
	Record(ctx context.Context, m MetricRecord)
}

type PrometheusCollector struct {
	latencies   *prometheus.HistogramVec
	errors      *prometheus.CounterVec
	quotaUsage  *prometheus.GaugeVec
	concurrency *prometheus.GaugeVec
	queueDepth  *prometheus.GaugeVec
	rejections  *prometheus.CounterVec
	registry    *prometheus.Registry
}

func NewPrometheusCollector() *PrometheusCollector {
	reg := prometheus.NewRegistry()

	pc := &PrometheusCollector{
		registry: reg,
		latencies: prometheus.NewHistogramVec(
			prometheus.HistogramOpts{
				Name: "agent_request_duration_seconds",
				Help: "Request latency distribution",
			},
			[]string{"agent_type", "status"},
		),
		errors: prometheus.NewCounterVec(
			prometheus.CounterOpts{
				Name: "agent_errors_total",
				Help: "Total errors by type",
			},
			[]string{"error_type"},
		),
		quotaUsage: prometheus.NewGaugeVec(
			prometheus.GaugeOpts{
				Name: "gemini_quota_tokens_remaining",
				Help: "Remaining quota tokens",
			},
			[]string{"model_variant"},
		),
		concurrency: prometheus.NewGaugeVec(
			prometheus.GaugeOpts{
				Name: "agent_concurrent_requests",
				Help: "Current concurrent requests",
			},
			[]string{"pool"},
		),
		queueDepth: prometheus.NewGaugeVec(
			prometheus.GaugeOpts{
				Name: "agent_queue_depth",
				Help: "Current queue depth",
			},
			[]string{"pool"},
		),
		rejections: prometheus.NewCounterVec(
			prometheus.CounterOpts{
				Name: "agent_rejections_total",
				Help: "Total rejections by type",
			},
			[]string{"rejection_type"},
		),
	}

	reg.MustRegister(pc.latencies, pc.errors, pc.quotaUsage, pc.concurrency, pc.queueDepth, pc.rejections)

	return pc
}

func (pc *PrometheusCollector) Record(ctx context.Context, m MetricRecord) {
	switch m.Type {
	case MetricLatency:
		pc.latencies.With(prometheus.Labels(m.Labels)).Observe(m.Value)
	case MetricError:
		pc.errors.With(prometheus.Labels(m.Labels)).Inc()
	case MetricQuotaUsage:
		pc.quotaUsage.With(prometheus.Labels(m.Labels)).Set(m.Value)
	case MetricConcurrency:
		pc.concurrency.With(prometheus.Labels(m.Labels)).Set(m.Value)
	case MetricQueueDepth:
		pc.queueDepth.With(prometheus.Labels(m.Labels)).Set(m.Value)
	case MetricRejection:
		pc.rejections.With(prometheus.Labels(m.Labels)).Inc()
	}
}

func (pc *PrometheusCollector) Handler() http.Handler {
	return promhttp.HandlerFor(pc.registry, promhttp.HandlerOpts{})
}
