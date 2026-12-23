# Chapter 5: tools

The agent can now look up alert history, runbooks and service health while it triages. Each tool calls an HTTP service with timeouts and retries. If a tool fails, the model is told and answers without that data.

You need Go 1.26.12 or later and one of:

- Google AI Studio: `GOOGLE_API_KEY`
- Vertex AI: `gcloud auth application-default login`, then `GOOGLE_GENAI_USE_VERTEXAI=true`, `GOOGLE_CLOUD_PROJECT` and `GOOGLE_CLOUD_LOCATION=global`

Run it from this folder (Bash; use Git Bash on Windows). `cmd/devservices` stands in for the three services, so start it in a terminal of its own:

    go run ./cmd/devservices

    export GOOGLE_API_KEY="your-api-key"
    go run ./cmd/incidentops

Send an incident with its alert. Each request makes one or more model calls on your account:

    curl -X POST http://localhost:8080/api/v1/alerts \
      -H "Content-Type: application/json" \
      -d '{"incident":{"id":"inc-1","title":"High latency","affected_service":"payment-api","severity":4},"alert":{"id":"alert-001","summary":"p99 latency above 2s","service_name":"payment-api","severity":4}}'

The first terminal shows every request that a tool sends. The model decides which tools it calls.

Other settings:

- `ALERT_SERVICE_URL` (default http://localhost:9001), `RUNBOOK_SERVICE_URL` (default http://localhost:9002), `HEALTH_SERVICE_URL` (default http://localhost:9003)
- `PORT` (default 8080), `ENVIRONMENT` (default development)
- `OTEL_EXPORTER_OTLP_ENDPOINT` (default localhost:4317), `OTEL_INSECURE` (default true)

The endpoint has no authentication. Keep it on your own machine or a private network.
