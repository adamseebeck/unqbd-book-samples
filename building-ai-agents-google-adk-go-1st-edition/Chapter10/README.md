# IncidentOps Copilot after Chapter 10

The project from Chapter 9, plus a gate that holds a sensitive action until an operator approves it:

- `internal/approval` holds the gate, the operator sign-in, the HTTP endpoints, the audit log, and the PostgreSQL store.
- `internal/controller/approval.go` runs a rollback behind the gate. The rollback itself only writes a log line; replace it with a call to your deployment system.
- `config/approvals.yaml` says which actions need approval, for how long a request is valid, and who may decide.
- `migrations/001_approvals.sql` creates the three tables.

## What you need

- Go 1.26.12 or later
- A Gemini API key, or a Google Cloud project with Vertex AI (see Chapter 2)
- For the approval routes: a PostgreSQL database, `psql`, and `openssl`
- For the tests: nothing else

## Run the tests

```
go test ./internal/approval ./internal/config ./internal/workflow ./internal/controller
```

## Run the service with approvals

Turn off `sslmode` only for a database on your own computer. For any other, use `sslmode=verify-full`: the default encrypts the connection but does not check which server answers.

```
export GOOGLE_API_KEY="your-api-key"
export DATABASE_URL="postgres://incidentops:your-password@localhost/incidentops?sslmode=disable"
psql "$DATABASE_URL" -f migrations/001_approvals.sql
export ALICE_TOKEN="$(openssl rand -hex 32)"
export OPERATOR_TOKENS="alice:$ALICE_TOKEN"
echo "$ALICE_TOKEN"
go run ./cmd/incidentops
```

In a second terminal, set `ALICE_TOKEN` to the value that `echo` printed, then start a rollback:

```
curl -X POST http://localhost:8080/api/v1/rollbacks \
  -H "Authorization: Bearer $ALICE_TOKEN" \
  -d '{"incident_id":"INC-42","service_name":"checkout-api"}'
```

`GET /api/v1/approvals/pending` lists what waits, and `POST /api/v1/approvals/resolve` decides. Chapter 10 shows both calls. Serve these routes over HTTPS outside your own computer.

## Settings

| Name | Used by | Meaning |
|---|---|---|
| `DATABASE_URL` | service | PostgreSQL connection. Without it the approval routes are off and the rest of the service works as before. |
| `OPERATOR_TOKENS` | service | `name:token` pairs separated by commas, each token at least 32 characters. Required with `DATABASE_URL`. Keep it in a secret store. |
| `A2A_SHARED_TOKEN` | `cmd/a2ademo` | Token that callers of an agent must send. The program stops without it. |
| `GOOGLE_API_KEY` | service | Gemini API key |
| `GOOGLE_GENAI_USE_VERTEXAI`, `GOOGLE_CLOUD_PROJECT`, `GOOGLE_CLOUD_LOCATION` | service | Use these three instead of the key for Vertex AI |
| `PORT`, `ENVIRONMENT` | service | Port (default 8080) and `development` or `production` |
| `OTEL_EXPORTER_OTLP_ENDPOINT`, `OTEL_INSECURE` | service | Where traces go (Chapter 4) |
| `ALERT_SERVICE_URL`, `RUNBOOK_SERVICE_URL`, `HEALTH_SERVICE_URL` | service | The services behind the tools (Chapter 5) |
| `AGENT_CONFIG_DIR` | service | Folder with the agent YAML files (Chapter 7) |
