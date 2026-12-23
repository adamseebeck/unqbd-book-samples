# IncidentOps Copilot after Chapter 8

The triage service from Chapter 7, plus two ways for agents to hand work to each other:

- `internal/handoff` uses the official A2A library. `SendHandoff` calls any A2A agent, `ServeADKAgent` offers an ADK agent to other agents, and `NewRemoteAgent` turns a remote agent into an ADK agent.
- `internal/a2a` is IncidentOps's own message layer for calls between its own services. It is modeled on A2A but is not its wire format.
- `internal/bearer` checks the token that callers must send.
- `cmd/a2ademo` hands an incident to a diagnostics agent and the result to a communications agent.

## What you need

- Go 1.26.12 or later
- For the service: a Gemini API key, or a Google Cloud project with Vertex AI (see Chapter 2)
- For the demo and the tests: nothing else

## Run the demo

```
export A2A_SHARED_TOKEN="any-long-random-string"
go run ./cmd/a2ademo
```

## Run the tests

```
go test ./internal/a2a ./internal/handoff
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
