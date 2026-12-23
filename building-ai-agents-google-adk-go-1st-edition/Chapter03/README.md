# Chapter 3: agent, runner, and session

The service now sends each alert to Gemini through an ADK agent. The agent and the prompt template are created once at startup; every request gets its own session and runner. The model's text comes back in `assessment`; `severity` and `next_steps` stay empty until Chapter 4.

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

Other settings: `PORT` (default 8080), `ENVIRONMENT` (default development).

The endpoint has no authentication. Keep it on your own machine or a private network.
