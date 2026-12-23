# IncidentOps Copilot after Chapter 9

The project from Chapter 8, plus workflows that run steps in order, in parallel, or in a loop:

- `internal/workflow/native.go` builds the incident flow as one ADK graph.
- The other files in `internal/workflow` hold the orchestrators, the saved state, and the recovery plugins of this chapter.
- `internal/controller` runs triage, diagnostics, and severity refinement with them.
- `cmd/workflowdemo` runs all three against the diagnostics agent from Chapter 8 and prints the result.

## What you need

- Go 1.26.12 or later
- For the service: a Gemini API key, or a Google Cloud project with Vertex AI (see Chapter 2)
- For the demo and the tests: nothing else

## Run the demo

```
go run ./cmd/workflowdemo
```

## Run the tests

```
go test ./internal/workflow ./internal/controller
```

## Run the service

```
export GOOGLE_API_KEY="your-api-key"
go run ./cmd/incidentops
```

```
curl -X POST http://localhost:8080/api/v1/alerts \
  -H "Content-Type: application/json" \
  -d '{"incident":{"id":"INC-42","title":"Checkout 5xx spike","affected_service":"checkout-api","severity":3},"alert":{"summary":"5xx rate above 10 percent","service_name":"checkout-api","severity":3}}'
```

## Settings

| Name | Used by | Meaning |
|---|---|---|
| `A2A_SHARED_TOKEN` | `cmd/a2ademo` | Token that callers of an agent must send. The program stops without it. |
| `GOOGLE_API_KEY` | service | Gemini API key |
| `GOOGLE_GENAI_USE_VERTEXAI`, `GOOGLE_CLOUD_PROJECT`, `GOOGLE_CLOUD_LOCATION` | service | Use these three instead of the key for Vertex AI |
| `PORT`, `ENVIRONMENT` | service | Port (default 8080) and `development` or `production` |
| `OTEL_EXPORTER_OTLP_ENDPOINT`, `OTEL_INSECURE` | service | Where traces go (Chapter 4) |
| `ALERT_SERVICE_URL`, `RUNBOOK_SERVICE_URL`, `HEALTH_SERVICE_URL` | service | The services behind the tools (Chapter 5) |
| `AGENT_CONFIG_DIR` | service | Folder with the agent YAML files (Chapter 7) |
