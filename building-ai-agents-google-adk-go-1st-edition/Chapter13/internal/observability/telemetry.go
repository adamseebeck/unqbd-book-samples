package observability

import (
	"cmp"
	"context"
	"fmt"
	"strings"
	"sync"
	"time"

	"go.opentelemetry.io/otel"
	"go.opentelemetry.io/otel/attribute"
	"go.opentelemetry.io/otel/exporters/otlp/otlptrace/otlptracegrpc"
	"go.opentelemetry.io/otel/propagation"
	"go.opentelemetry.io/otel/sdk/resource"
	sdktrace "go.opentelemetry.io/otel/sdk/trace"
	semconv "go.opentelemetry.io/otel/semconv/v1.24.0"
	"google.golang.org/grpc"
	"google.golang.org/grpc/credentials/oauth"
)

// SamplingStrategy determines which traces to record.
type SamplingStrategy int

const (
	SamplingAlwaysOn SamplingStrategy = iota
	SamplingProbabilistic
	SamplingRateLimiting
)

// BatchConfig controls span export buffering. Fields left at zero get a default.
type BatchConfig struct {
	MaxQueueSize       int
	BatchTimeout       time.Duration
	ExportTimeout      time.Duration
	MaxExportBatchSize int
}

// TelemetryConfig aggregates advanced tracing configuration.
type TelemetryConfig struct {
	ServiceName      string
	ServiceVersion   string
	Endpoint         string // OTLP collector; empty means no collector
	Insecure         bool
	ProjectID        string // Google Cloud project for Cloud Trace; empty means none
	Timeout          time.Duration
	SamplingStrategy SamplingStrategy
	SamplingRate     float64 // 0.0 to 1.0 for probabilistic
	RateLimit        int     // new traces per second for rate limiting
	BatchConfig      BatchConfig
}

// InitializeAdvancedTracer installs the one tracer provider of the process,
// with sampling, batching, and an exporter for each configured destination.
func InitializeAdvancedTracer(ctx context.Context, cfg TelemetryConfig) (*sdktrace.TracerProvider, error) {
	attributes := []attribute.KeyValue{
		semconv.ServiceName(cfg.ServiceName),
		semconv.ServiceVersion(cfg.ServiceVersion),
	}

	var exporters []sdktrace.SpanExporter
	if cfg.Endpoint != "" {
		exporter, err := newCollectorExporter(ctx, cfg)
		if err != nil {
			return nil, fmt.Errorf("creating OTLP exporter: %w", err)
		}
		exporters = append(exporters, exporter)
	}
	if cfg.ProjectID != "" {
		exporter, err := NewGoogleCloudExporter(ctx, cfg.ProjectID)
		if err != nil {
			return nil, fmt.Errorf("creating Google Cloud exporter: %w", err)
		}
		exporters = append(exporters, exporter)
		attributes = append(attributes, attribute.String("gcp.project_id", cfg.ProjectID))
	}

	res, err := resource.New(ctx, resource.WithAttributes(attributes...))
	if err != nil {
		return nil, err
	}

	var sampler sdktrace.Sampler
	switch cfg.SamplingStrategy {
	case SamplingProbabilistic:
		sampler = sdktrace.ParentBased(sdktrace.TraceIDRatioBased(cfg.SamplingRate))
	case SamplingRateLimiting:
		sampler = sdktrace.ParentBased(&rateLimitingSampler{limit: cfg.RateLimit})
	default:
		sampler = sdktrace.AlwaysSample()
	}

	options := []sdktrace.TracerProviderOption{
		sdktrace.WithResource(res),
		sdktrace.WithSampler(sampler),
	}
	for _, exporter := range exporters {
		// Without the defaults, a queue size of zero would drop every span.
		options = append(options, sdktrace.WithBatcher(RedactToolPayloads(exporter),
			sdktrace.WithMaxQueueSize(cmp.Or(cfg.BatchConfig.MaxQueueSize, 2048)),
			sdktrace.WithBatchTimeout(cmp.Or(cfg.BatchConfig.BatchTimeout, time.Second)),
			sdktrace.WithExportTimeout(cmp.Or(cfg.BatchConfig.ExportTimeout, 10*time.Second)),
			sdktrace.WithMaxExportBatchSize(cmp.Or(cfg.BatchConfig.MaxExportBatchSize, 512)),
		))
	}

	tp := sdktrace.NewTracerProvider(options...)
	otel.SetTracerProvider(tp)
	otel.SetTextMapPropagator(propagation.TraceContext{})
	return tp, nil
}

func newCollectorExporter(ctx context.Context, cfg TelemetryConfig) (sdktrace.SpanExporter, error) {
	// WithEndpoint takes host:port, so drop the http:// that the usual setting has.
	endpoint := cfg.Endpoint
	if _, host, found := strings.Cut(endpoint, "://"); found {
		endpoint = host
	}
	opts := []otlptracegrpc.Option{
		otlptracegrpc.WithEndpoint(endpoint),
		otlptracegrpc.WithTimeout(cmp.Or(cfg.Timeout, 10*time.Second)),
	}
	if cfg.Insecure && !strings.HasPrefix(cfg.Endpoint, "https://") {
		opts = append(opts, otlptracegrpc.WithInsecure())
	}
	return otlptracegrpc.New(ctx, opts...)
}

// NewGoogleCloudExporter sends spans to Google Cloud's OTLP endpoint, which
// stores them in Cloud Trace. It signs in with Application Default Credentials.
func NewGoogleCloudExporter(ctx context.Context, projectID string) (sdktrace.SpanExporter, error) {
	// The credentials keep this context to renew their token, so it must not expire.
	creds, err := oauth.NewApplicationDefault(context.WithoutCancel(ctx), "https://www.googleapis.com/auth/cloud-platform")
	if err != nil {
		return nil, err
	}
	return otlptracegrpc.New(ctx,
		otlptracegrpc.WithEndpointURL("https://telemetry.googleapis.com"),
		otlptracegrpc.WithHeaders(map[string]string{"x-goog-user-project": projectID}),
		otlptracegrpc.WithDialOption(grpc.WithPerRPCCredentials(creds)),
	)
}

// rateLimitingSampler records at most limit new traces per second. Wrapped in
// ParentBased, it decides once per trace; child spans follow that decision.
type rateLimitingSampler struct {
	limit int

	mu     sync.Mutex
	second int64
	count  int
}

func (s *rateLimitingSampler) ShouldSample(p sdktrace.SamplingParameters) sdktrace.SamplingResult {
	s.mu.Lock()
	defer s.mu.Unlock()
	if now := time.Now().Unix(); now != s.second {
		s.second, s.count = now, 0
	}
	if s.count >= s.limit {
		return sdktrace.NeverSample().ShouldSample(p)
	}
	s.count++
	return sdktrace.AlwaysSample().ShouldSample(p)
}

func (s *rateLimitingSampler) Description() string {
	return "RateLimitingSampler"
}
