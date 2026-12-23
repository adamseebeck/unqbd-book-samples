# Chapter 6: two models, safety settings, and fallback

Critical incidents (severity 4) now go to Gemini Pro, all others to Gemini Flash. If Pro answers with a rate limit (429) or is overloaded (503), Flash takes over and the log says so. The thinking level, the token limit and the safety thresholds are set in code and sent with every request. A long runbook is cached between the model calls of one alert.

You need Go 1.26.12 or later and one of:

- Google AI Studio: `GOOGLE_API_KEY`
- Vertex AI: `gcloud auth application-default login`, then `GOOGLE_GENAI_USE_VERTEXAI=true`, `GOOGLE_CLOUD_PROJECT` and `GOOGLE_CLOUD_LOCATION=global`

The free tier of the Gemini API does not include the Pro model. Use a key with billing enabled to see Pro answer.

Run it from this folder (Bash; use Git Bash on Windows). `cmd/devservices` stands in for the three services that the tools call, so start it in a terminal of its own:

    go run ./cmd/devservices

    export GOOGLE_API_KEY="your-api-key"
    go run ./cmd/incidentops

Send a critical incident. Change both severity values to 2 for a medium one. Each request makes one or more model calls on your account:

    curl -X POST http://localhost:8080/api/v1/alerts \
      -H "Content-Type: application/json" \
      -d '{"incident":{"id":"inc-1","title":"Checkout failing","affected_service":"checkout-api","severity":4},"alert":{"id":"alert-001","summary":"5xx above 20 percent","service_name":"checkout-api","severity":4}}'

Other settings:

- `ALERT_SERVICE_URL` (default http://localhost:9001), `RUNBOOK_SERVICE_URL` (default http://localhost:9002), `HEALTH_SERVICE_URL` (default http://localhost:9003)
- `PORT` (default 8080), `ENVIRONMENT` (default development)
- `OTEL_EXPORTER_OTLP_ENDPOINT` (default localhost:4317), `OTEL_INSECURE` (default true)

The endpoint has no authentication. Keep it on your own machine or a private network.
