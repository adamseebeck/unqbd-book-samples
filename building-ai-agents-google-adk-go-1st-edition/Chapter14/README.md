# IncidentOps Copilot after Chapter 14

The service from Chapter 13, hardened. `POST /api/v1/alerts` now goes through these guards:

- A repeated alert with the same `Idempotency-Key` header is not triaged twice: 202 when it is done, 409 while it is running. A failed attempt frees the key, so a retry is processed.
- Limits on parallel triages, waiting requests, and estimated tokens per minute, and a time limit of 20 seconds for each triage.
- A circuit breaker that stops calling the model after five failures and tries again after 30 seconds.
- A fallback answer (the last result for the same alert, or a simple rule) when the model is overloaded or too slow, when too many requests wait, or when the token budget is used up. With 50 requests at work, the service answers 503.
- `/metrics` for Prometheus, and `/health/ready`, which fails only when the database or, in production, a secret cannot be reached. An open breaker is reported as degraded with status 200.

You need Go 1.26.12 or later (the `go` command fetches the newer version that `go.mod` names), a Gemini API key or a Google Cloud project with Vertex AI (see Chapter 2), and a PostgreSQL database with `psql`. The service does not start without `DATABASE_URL`.

Run it from this folder (Bash; use Git Bash on Windows). `cmd/devservices` stands in for the three services that the tools call, so start it in a terminal of its own:

    go run ./cmd/devservices

Turn off `sslmode` only for a database on your own computer. For any other, use `sslmode=verify-full`: the default encrypts the connection but does not check which server answers. `OPERATOR_TOKENS` holds the operators of the approval routes from Chapter 10:

    export GOOGLE_API_KEY="your-api-key"
    export DATABASE_URL="postgres://incidentops:your-password@localhost/incidentops?sslmode=disable"
    export OPERATOR_TOKENS="alice:$(openssl rand -hex 32)"
    psql "$DATABASE_URL" -f migrations/001_approvals.sql -f migrations/002_idempotency.sql
    go run ./cmd/incidentops

Send an alert twice. The first call makes one or more model calls on your account, the second answers 202 without any:

    curl -i -X POST http://localhost:8080/api/v1/alerts \
      -H "Content-Type: application/json" \
      -H "Idempotency-Key: alert-001" \
      -d '{"incident":{"id":"INC-42","severity":3},"alert":{"id":"alert-001","summary":"5xx rate above 10 percent","service_name":"checkout-api","severity":3}}'

    curl http://localhost:8080/health/ready
    curl http://localhost:8080/metrics

Settings that this chapter changes:

- `DATABASE_URL`: now required

All other settings are as in Chapters 7, 10, 11, and 13, and so is the deployment with `go run ./cmd/deploy`. Change the limits in `cmd/incidentops/hardening.go`.

The endpoint has no authentication, and neither has `/metrics`. The service answers on every network your computer is in, so keep it behind a firewall, on a private network, or behind the Cloud Run Invoker role.
