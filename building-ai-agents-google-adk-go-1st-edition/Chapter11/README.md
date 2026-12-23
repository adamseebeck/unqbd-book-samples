# IncidentOps Copilot after Chapter 11

The triage service from Chapter 10 with one trace for each request: the HTTP request, the agent, every model call, and every tool call.

- `internal/observability` installs one OpenTelemetry tracer provider. It sends spans to a collector, to Google Cloud Trace, or to both.
- Prompts, answers, tool arguments, tool results, and the error text of tools never leave the process. `RedactToolPayloads` removes them from every span, whatever ADK is set to record.
- `/debug/traces` lists open spans and the last 100 finished ones. It has a port of its own that only this machine can reach.
- Rollbacks from Chapter 10 show the confirmation gate and the resumption after the decision. Workflow steps and A2A calls get spans when your code uses the workflow controller, `NewTracedClient`, and `NewTracedHandler`.

You need Go 1.26.12 or later and a Gemini API key, or a Google Cloud project with Vertex AI (see Chapter 2). A trace collector is optional: without one, the service runs and logs that spans could not be sent.

Run it from this folder (Bash; use Git Bash on Windows). `cmd/devservices` stands in for the three services that the tools call, so start it in a terminal of its own:

    go run ./cmd/devservices

    export GOOGLE_API_KEY="your-api-key"
    go run ./cmd/incidentops

Send an alert. It makes one or more model calls on your account. Then look at its spans:

    curl -X POST http://localhost:8080/api/v1/alerts \
      -H "Content-Type: application/json" \
      -d '{"incident":{"id":"inc-1","title":"Checkout failing","affected_service":"checkout-api","severity":3},"alert":{"id":"alert-001","summary":"5xx above 20 percent","service_name":"checkout-api","severity":3}}'

    curl http://localhost:6060/debug/traces

Settings that this chapter adds or changes:

- `DEBUG_PORT` (default 6060): the port of `/debug/traces` on 127.0.0.1
- `OTEL_EXPORTER_OTLP_ENDPOINT` (default localhost:4317): the collector
- `OTEL_INSECURE` (default true): set it to false for a collector with TLS; an `https://` address always uses TLS
- `ENVIRONMENT=production`: keeps one trace in ten, sends it to Cloud Trace in the project named by `GOOGLE_CLOUD_PROJECT`, and uses a collector only if you name one. It needs Google credentials (`gcloud auth application-default login`), the Telemetry API, and the role `roles/telemetry.tracesWriter`

All other settings are as in Chapters 7 and 10. The alert endpoint has no authentication, and the service answers on every network your computer is in. Keep it behind a firewall or on a private network.
