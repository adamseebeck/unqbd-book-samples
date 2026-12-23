# Chapter 2: ADK setup

The Chapter 1 service, now with ADK for Go in the module. It checks its ADK settings at startup and stops with a clear message if one is missing. No model is called yet.

You need Go 1.26.12 or later and one of:

- Google AI Studio: `GOOGLE_API_KEY`
- Vertex AI: `gcloud auth application-default login`, then `GOOGLE_GENAI_USE_VERTEXAI=true`, `GOOGLE_CLOUD_PROJECT` and `GOOGLE_CLOUD_LOCATION=global`

Run the checks and the service from this folder (Bash; use Git Bash on Windows):

    go test ./...
    export GOOGLE_API_KEY="your-api-key"
    go run ./cmd/incidentops

Send an alert:

    curl -X POST http://localhost:8080/api/v1/alerts \
      -H "Content-Type: application/json" \
      -d '{"id":"alert-001","fingerprint":"abc123","summary":"High latency detected","service_name":"payment-api","severity":4}'

Other settings: `PORT` (default 8080), `ENVIRONMENT` (default development).
