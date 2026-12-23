# Chapter 4: structured triage with tracing

The agent now answers with JSON that matches a schema. The service checks that answer, returns `assessment`, `severity` and `next_steps`, sorts failures into transient, validation, context and unknown, and sends OpenTelemetry traces.

You need Go 1.26.12 or later and one of:

- Google AI Studio: `GOOGLE_API_KEY`
- Vertex AI: `gcloud auth application-default login`, then `GOOGLE_GENAI_USE_VERTEXAI=true`, `GOOGLE_CLOUD_PROJECT` and `GOOGLE_CLOUD_LOCATION=global`

Run it from this folder (Bash; use Git Bash on Windows):

    export GOOGLE_API_KEY="your-api-key"
    go run ./cmd/incidentops

Send an incident with its alert. Each request is a model call on your account:

    curl -X POST http://localhost:8080/api/v1/alerts \
      -H "Content-Type: application/json" \
      -d '{"incident":{"id":"inc-1","title":"High latency","affected_service":"payment-api","severity":4},"alert":{"id":"alert-001","summary":"p99 latency above 2s","service_name":"payment-api","severity":4}}'

Other settings:

- `PORT` (default 8080), `ENVIRONMENT` (default development)
- `OTEL_EXPORTER_OTLP_ENDPOINT` (default localhost:4317): the trace collector, over gRPC
- `OTEL_INSECURE` (default true): set it to false for a collector with TLS

Without a collector the service works as usual; it logs export errors and drops the traces.

The endpoint has no authentication. Keep it on your own machine or a private network.
