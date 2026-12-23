# Chapter 1: baseline server

A Go HTTP service that accepts an alert, turns it into an incident, logs it, and answers 202. No agent yet.

You need Go 1.26.12 or later.

Run it from this folder:

    go run ./cmd/incidentops

Send an alert (Bash; use Git Bash on Windows):

    curl -X POST http://localhost:8080/api/v1/alerts \
      -H "Content-Type: application/json" \
      -d '{"id":"alert-001","fingerprint":"abc123","summary":"High latency detected","service_name":"payment-api","severity":4}'

The answer is `{"incident":"abc123","status":"received"}`.

Settings: `PORT` (default 8080).

The endpoint has no authentication. Keep it on your own machine or a private network.
