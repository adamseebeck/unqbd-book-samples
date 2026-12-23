package handoff

import (
	"net/http"

	"github.com/a2aproject/a2a-go/v2/a2a"
	"github.com/a2aproject/a2a-go/v2/a2asrv"
	"google.golang.org/adk/v2/agent"
	"google.golang.org/adk/v2/agent/remoteagent/v2"
	"google.golang.org/adk/v2/auth"
	"google.golang.org/adk/v2/runner"
	"google.golang.org/adk/v2/server/adka2a/v2"
	"google.golang.org/adk/v2/session"

	"incidentops/internal/bearer"
)

// NewAgentServer serves an agent's card and its JSON-RPC endpoint. publicURL is
// the address other agents use to reach this service.
func NewAgentServer(publicURL, token string, card a2a.AgentCard, executor a2asrv.AgentExecutor) http.Handler {
	card.Version = "1.0.0"
	card.SupportedInterfaces = []*a2a.AgentInterface{
		a2a.NewAgentInterface(publicURL+"/invoke", a2a.TransportProtocolJSONRPC),
	}
	card.SecuritySchemes = a2a.NamedSecuritySchemes{"token": a2a.HTTPAuthSecurityScheme{Scheme: "Bearer"}}
	card.SecurityRequirements = a2a.SecurityRequirementsOptions{{"token": {}}}

	mux := http.NewServeMux()
	mux.Handle(a2asrv.WellKnownAgentCardPath, a2asrv.NewStaticAgentCardHandler(&card))
	mux.Handle("/invoke", bearer.RequireToken(token, a2asrv.NewJSONRPCHandler(a2asrv.NewHandler(executor))))
	return mux
}

// ServeADKAgent lets A2A clients in any language call an ADK agent.
func ServeADKAgent(publicURL, token string, a agent.Agent) http.Handler {
	card := a2a.AgentCard{
		Name:               a.Name(),
		Description:        a.Description(),
		DefaultInputModes:  []string{"text/plain"},
		DefaultOutputModes: []string{"text/plain"},
		Skills:             adka2a.BuildAgentSkills(a),
		Capabilities:       a2a.AgentCapabilities{Streaming: true},
	}
	return NewAgentServer(publicURL, token, card, adka2a.NewExecutor(adka2a.ExecutorConfig{
		RunnerConfig: runner.Config{AppName: a.Name(), Agent: a, SessionService: session.InMemoryService()},
	}))
}

// NewRemoteAgent makes an A2A agent, whatever its language, usable as an ADK agent.
// A parent agent reads the description to decide when to transfer to it.
func NewRemoteAgent(name, description, baseURL, token string) (agent.Agent, error) {
	return remoteagent.NewA2A(remoteagent.A2AConfig{
		Name:              name,
		Description:       description,
		AgentCardProvider: remoteagent.NewAgentCardProvider(baseURL),
		Auth:              auth.StaticToken(token),
	})
}
