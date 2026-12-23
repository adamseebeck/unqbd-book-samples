# IncidentOps Copilot after Chapter 13

The service from Chapter 12, plus everything that puts it on Google Cloud:

- `cmd/deploy` uploads this folder, builds the image with Cloud Build, and deploys it to Cloud Run. A second run updates the service.
- `internal/deploy` holds the deployers for Cloud Run, Vertex AI Agent Engine, and GKE. The service itself never imports it.
- `internal/cloud` reads Secret Manager. In production, `/health/ready` answers 200 only when both secrets can be read.
- `cmd/triageagent` is the agent for Agent Engine, deployed with `adkgo deploy agentengine` or as an image of your own (`Dockerfile.agent`).

You need Go 1.26.12 or later (the `go` command fetches the newer version that `go.mod` names) and, for a deployment, a Google Cloud project with billing, the gcloud CLI, and a PostgreSQL database that Google Cloud can reach over TLS, with the tables from `migrations/`. Docker is not needed.

## Run it on your own computer

Bash; use Git Bash on Windows. `cmd/devservices` stands in for the three services that the tools call, so start it in a terminal of its own:

    go run ./cmd/devservices

    export GOOGLE_API_KEY="your-api-key"
    go run ./cmd/incidentops

Send an alert. It makes one or more model calls on your account:

    curl -X POST http://localhost:8080/api/v1/alerts \
      -H "Content-Type: application/json" \
      -d '{"incident":{"id":"INC-42","severity":3},"alert":{"summary":"5xx rate above 10 percent","service_name":"checkout-api","severity":3}}'

## Deploy it to Cloud Run

First prepare the project once, with the commands in Step 1 (services, image repository, bucket, two service accounts, roles) and Step 2 (the secrets `postgres-database-url` and `operator-tokens`) of Chapter 13. Then:

    gcloud auth application-default login
    export GCP_PROJECT_ID="your-project-id" GCP_REGION="us-central1"
    go run ./cmd/deploy

This costs money: one instance runs at all times. Set `MinInstances` to 0 in `cmd/deploy/main.go` to let it stop when nobody calls it.

The upload leaves out files and folders that start with a dot, such as `.env`. Everything else in this folder goes to your bucket, so keep keys out of it.

## Settings

- `cmd/deploy`: `GCP_PROJECT_ID`, `GCP_REGION`, and, passed on to the service, `ALERT_SERVICE_URL`, `RUNBOOK_SERVICE_URL`, `HEALTH_SERVICE_URL`
- `cmd/incidentops`: the settings of Chapters 7, 10, and 11. `ENVIRONMENT=production` also turns on the check of the two secrets and needs Google credentials
- `cmd/triageagent`: `GOOGLE_CLOUD_PROJECT`, `GOOGLE_CLOUD_AGENT_ENGINE_LOCATION`, `GOOGLE_CLOUD_AGENT_ENGINE_ID`. Agent Engine sets them

The alert endpoint has no sign-in of its own. On your own computer, keep it there or on a private network. On Cloud Run, only callers with the role Cloud Run Invoker get through; never give that role to `allUsers`.
