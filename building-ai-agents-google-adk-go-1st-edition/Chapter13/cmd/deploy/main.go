// cmd/deploy/main.go
// Builds the container image and deploys it to Cloud Run.
package main

import (
	"context"
	"log"
	"os"
	"time"

	"incidentops/internal/deploy"
)

func main() {
	ctx, cancel := context.WithTimeout(context.Background(), 20*time.Minute)
	defer cancel()

	gcpCfg, err := deploy.NewGCPConfig(os.Getenv("GCP_PROJECT_ID"), os.Getenv("GCP_REGION"), "incidentops-copilot", deploy.TargetCloudRun)
	if err != nil {
		log.Fatalf("Invalid config: %v", err)
	}

	containerSpec := deploy.ContainerSpec{
		ImageName:    "incidentops-copilot",
		Dockerfile:   "Dockerfile",
		BuildContext: ".",
		SourceBucket: gcpCfg.ProjectID + "-build-source",
		// A new tag every time: a new revision starts only when the image name changes
		Tags: []string{time.Now().UTC().Format("20060102-150405")},
	}

	cloudRunSpec := deploy.CloudRunServiceConfig{
		Concurrency:    20,
		MinInstances:   1,
		MaxInstances:   10,
		Memory:         "1Gi",
		CPU:            "1",
		ServiceAccount: "incidentops-sa@" + gcpCfg.ProjectID + ".iam.gserviceaccount.com",
		EnvVars: map[string]string{
			"ENVIRONMENT":               "production",
			"GOOGLE_GENAI_USE_VERTEXAI": "true",
			"GOOGLE_CLOUD_PROJECT":      gcpCfg.ProjectID,
			"GOOGLE_CLOUD_LOCATION":     "global", // where the models are, not the container
			"ALERT_SERVICE_URL":         os.Getenv("ALERT_SERVICE_URL"),
			"RUNBOOK_SERVICE_URL":       os.Getenv("RUNBOOK_SERVICE_URL"),
			"HEALTH_SERVICE_URL":        os.Getenv("HEALTH_SERVICE_URL"),
		},
		SecretRefs: map[string]string{
			"DATABASE_URL":    "postgres-database-url",
			"OPERATOR_TOKENS": "operator-tokens",
		},
	}

	builder := deploy.NewCloudBuildClient(gcpCfg.ProjectID, gcpCfg.Region, 15*time.Minute)
	deployer := deploy.NewMultiTargetDeployer(gcpCfg, builder, "")
	if err := deployer.BuildAndDeploy(ctx, gcpCfg, containerSpec, cloudRunSpec); err != nil {
		log.Fatalf("Deployment failed: %v", err)
	}
	log.Println("IncidentOps Copilot deployed successfully")
}
