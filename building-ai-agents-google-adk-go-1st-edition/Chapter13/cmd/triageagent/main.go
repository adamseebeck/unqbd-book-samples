// cmd/triageagent/main.go
// The triage agent as a program that Agent Engine can host.
package main

import (
	"context"
	"log"
	"os"

	"google.golang.org/adk/v2/agent"
	"google.golang.org/adk/v2/agent/llmagent"
	"google.golang.org/adk/v2/cmd/launcher"
	"google.golang.org/adk/v2/cmd/launcher/agentengine"
	"google.golang.org/adk/v2/model/gemini"
	"google.golang.org/adk/v2/session/vertexai"
	"google.golang.org/genai"

	triage "incidentops/internal/agent"
)

func main() {
	ctx := context.Background()

	// Agent Engine sets these three variables in the container
	projectID := os.Getenv("GOOGLE_CLOUD_PROJECT")
	location := os.Getenv("GOOGLE_CLOUD_AGENT_ENGINE_LOCATION")
	engineID := os.Getenv("GOOGLE_CLOUD_AGENT_ENGINE_ID")

	model, err := gemini.NewModel(ctx, string(triage.Gemini3Flash), &genai.ClientConfig{
		Backend:  genai.BackendVertexAI,
		Project:  projectID,
		Location: "global", // the model; the agent itself runs in one region
	})
	if err != nil {
		log.Fatalf("Failed to create model: %v", err)
	}

	triageAgent, err := llmagent.New(llmagent.Config{
		Name:        "triage_agent",
		Model:       model,
		Description: "Primary IncidentOps triage agent.",
		Instruction: "You are an expert site reliability engineer. Classify severity, " +
			"identify the likely contributing service, and propose the next runbook step.",
	})
	if err != nil {
		log.Fatalf("Failed to create agent: %v", err)
	}

	// Sessions live in Agent Engine, so every instance sees them
	sessions, err := vertexai.NewSessionService(ctx, vertexai.VertexAIServiceConfig{
		ProjectID:       projectID,
		Location:        location,
		ReasoningEngine: engineID,
	})
	if err != nil {
		log.Fatalf("Failed to create session service: %v", err)
	}

	l := agentengine.NewLauncher(engineID)
	cfg := &launcher.Config{AgentLoader: agent.NewSingleLoader(triageAgent), SessionService: sessions}
	if err := l.Execute(ctx, cfg, os.Args[1:]); err != nil {
		log.Fatalf("Run failed: %v\n\n%s", err, l.CommandLineSyntax())
	}
}
