// internal/agent/agent.go
package agent

import (
	"bytes"
	"context"
	"fmt"
	"text/template"
	"time"

	"github.com/google/uuid"
	"google.golang.org/adk/v2/agent"
	"google.golang.org/adk/v2/agent/llmagent"
	"google.golang.org/adk/v2/model"
	"google.golang.org/adk/v2/model/gemini"
	"google.golang.org/adk/v2/runner"
	"google.golang.org/adk/v2/session"
	"google.golang.org/adk/v2/tool"
	"google.golang.org/genai"
	"incidentops/internal/config"
	"incidentops/internal/domain"
)

// PromptComposer builds dynamic prompts from domain entities.
type PromptComposer struct {
	tmpl *template.Template
}

// NewPromptComposer compiles the triage template at startup.
func NewPromptComposer() (*PromptComposer, error) {
	const tmplText = `You are an incident triage assistant. Analyze the following:
Alert: {{.Alert.Summary}}
Service: {{.Alert.ServiceName}}
Severity: {{.Alert.Severity}}
Incident: {{.Incident.Title}}
Affected: {{.Incident.AffectedService}}

Provide assessment, severity, and next steps.`

	tmpl, err := template.New("triage").Parse(tmplText)
	if err != nil {
		return nil, fmt.Errorf("parsing template: %w", err)
	}
	return &PromptComposer{tmpl: tmpl}, nil
}

// Build generates the prompt string.
func (pc *PromptComposer) Build(inc domain.Incident, alert domain.Alert) (string, error) {
	var buf bytes.Buffer
	data := struct {
		Incident domain.Incident
		Alert    domain.Alert
	}{Incident: inc, Alert: alert}

	if err := pc.tmpl.Execute(&buf, data); err != nil {
		return "", fmt.Errorf("executing template: %w", err)
	}
	return buf.String(), nil
}

// AgentSession wraps an ADK session for request isolation.
type AgentSession struct {
	service   session.Service
	userID    string
	sessionID string
}

// NewAgentSession creates a new isolated session backed by an in-memory store.
func NewAgentSession(ctx context.Context) (*AgentSession, error) {
	svc := session.InMemoryService()
	userID := "system"
	sessID := uuid.NewString()
	_, err := svc.Create(ctx, &session.CreateRequest{
		AppName:   "incidentops",
		UserID:    userID,
		SessionID: sessID,
	})
	if err != nil {
		return nil, err
	}
	return &AgentSession{service: svc, userID: userID, sessionID: sessID}, nil
}

// ID returns the session identifier.
func (s *AgentSession) ID() string {
	return s.sessionID
}

// TriageAgent wraps the ADK agent.
type TriageAgent struct {
	agent agent.Agent
}

const defaultInstruction = "You are an incident triage assistant for cloud operations."

// NewTriageAgent creates the shared ADK LLM Agent with default generation settings.
// modelName selects the Gemini variant ("gemini-3.8-flash" for speed,
// "gemini-3.1-pro-preview" for reasoning); tools are bound at construction via
// llmagent.Config.Tools.
func NewTriageAgent(ctx context.Context, cfg *config.ADKConfig, modelName string, tools ...tool.Tool) (*TriageAgent, error) {
	if modelName == "" {
		modelName = string(Gemini3Flash)
	}
	modelCfg := NewModelConfig(ModelVariant(modelName)).
		WithGeneration(GenerationParameters{ThinkingLevel: genai.ThinkingLevelLow, MaxOutputTokens: 2048})
	return NewConfiguredTriageAgent(ctx, cfg, modelCfg, defaultInstruction, tools...)
}

// NewConfiguredTriageAgent creates the agent from a ModelConfig and an instruction,
// so the generation parameters and safety settings reach the Gemini request.
func NewConfiguredTriageAgent(ctx context.Context, cfg *config.ADKConfig, modelCfg *ModelConfig, instruction string, tools ...tool.Tool) (*TriageAgent, error) {
	if cfg == nil {
		return nil, fmt.Errorf("adk config is nil")
	}
	if err := cfg.Validate(); err != nil {
		return nil, fmt.Errorf("invalid config: %w", err)
	}
	generationConfig, err := modelCfg.BuildGenerationConfig()
	if err != nil {
		return nil, fmt.Errorf("invalid model configuration: %w", err)
	}

	clientCfg := &genai.ClientConfig{}
	if cfg.UseVertexAI {
		clientCfg.Backend = genai.BackendVertexAI
		clientCfg.Project = cfg.ProjectID
		clientCfg.Location = cfg.Location
	} else {
		clientCfg.APIKey = cfg.APIKey
	}

	model, err := gemini.NewModel(ctx, string(modelCfg.variant), clientCfg)
	if err != nil {
		return nil, fmt.Errorf("creating gemini model: %w", err)
	}

	// Define the JSON schema for structured output
	schema := &genai.Schema{
		Type: genai.TypeObject,
		Properties: map[string]*genai.Schema{
			"assessment": {
				Type:        genai.TypeString,
				Description: "Detailed analysis of the incident cause and impact",
			},
			"severity": {
				Type:        genai.TypeString,
				Enum:        []string{"critical", "high", "medium", "low"},
				Description: "Severity level of the incident",
			},
			"next_steps": {
				Type:        genai.TypeArray,
				Items:       &genai.Schema{Type: genai.TypeString},
				Description: "Ordered list of immediate remediation actions",
			},
		},
		Required: []string{"assessment", "severity", "next_steps"},
	}

	adkAgent, err := llmagent.New(llmagent.Config{
		Name:        "triage_agent",
		Model:       model,
		Description: "Incident triage assistant for cloud operations.",
		Instruction: instruction,
		Tools:       tools,
		// OutputSchema makes ADK request application/json that matches the schema.
		OutputSchema:          schema,
		GenerateContentConfig: generationConfig,
	})
	if err != nil {
		return nil, fmt.Errorf("creating llm agent: %w", err)
	}
	return &TriageAgent{agent: adkAgent}, nil
}

// AgentRunner executes model calls.
type AgentRunner struct {
	runner *runner.Runner
	sess   *AgentSession
}

// NewAgentRunner creates a runner bound to the shared agent and isolated session.
func NewAgentRunner(triageAgent *TriageAgent, sess *AgentSession) (*AgentRunner, error) {
	r, err := runner.New(runner.Config{
		AppName:        "incidentops",
		Agent:          triageAgent.agent,
		SessionService: sess.service,
		// Keep a long prompt with Google between the model calls of one run.
		ContextCache: &model.ContextCacheConfig{
			MinTokens: 4096,
			TTL:       5 * time.Minute,
		},
	})
	if err != nil {
		return nil, err
	}
	return &AgentRunner{runner: r, sess: sess}, nil
}

// Run drains the event iterator and returns the final event.
func (r *AgentRunner) Run(ctx context.Context, prompt string) (*session.Event, error) {
	msg := genai.NewContentFromText(prompt, genai.RoleUser)
	events := r.runner.Run(ctx, r.sess.userID, r.sess.sessionID, msg, agent.RunConfig{})
	var last *session.Event
	for ev, err := range events {
		if err != nil {
			return nil, err
		}
		last = ev
	}
	return last, nil
}
