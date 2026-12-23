package deploy

import (
	"context"
	"fmt"

	aiplatform "cloud.google.com/go/aiplatform/apiv1beta1"
	"cloud.google.com/go/aiplatform/apiv1beta1/aiplatformpb"
	"google.golang.org/adk/v2/server/agentengine"
	"google.golang.org/api/option"
)

// AgentEngineManifest defines the Vertex AI Agent Engine deployment specification.
type AgentEngineManifest struct {
	DisplayName    string
	Description    string
	ImageURI       string // container that runs the agentengine launcher from Step 5
	Location       string
	ServiceAccount string
	MinInstances   int32
	MaxInstances   int32
}

// VertexDeployer handles deployment to Vertex AI Agent Engine.
type VertexDeployer struct {
	config *GCPConfig
}

// NewVertexDeployer creates a deployer for Vertex AI.
func NewVertexDeployer(cfg *GCPConfig) *VertexDeployer {
	return &VertexDeployer{
		config: cfg,
	}
}

func (v *VertexDeployer) buildAgentSpec(manifest AgentEngineManifest) (*aiplatformpb.ReasoningEngineSpec, error) {
	// The methods that ADK's Agent Engine server answers
	methods, err := agentengine.ListClassMethods()
	if err != nil {
		return nil, err
	}

	return &aiplatformpb.ReasoningEngineSpec{
		DeploymentSource: &aiplatformpb.ReasoningEngineSpec_ContainerSpec_{
			ContainerSpec: &aiplatformpb.ReasoningEngineSpec_ContainerSpec{ImageUri: manifest.ImageURI},
		},
		// No API keys: the agent runs as this service account
		ServiceAccount: &manifest.ServiceAccount,
		DeploymentSpec: &aiplatformpb.ReasoningEngineSpec_DeploymentSpec{
			MinInstances: &manifest.MinInstances,
			MaxInstances: &manifest.MaxInstances,
		},
		AgentFramework: "google-adk",
		ClassMethods:   methods,
	}, nil
}

// DeployAgent registers an agent with Vertex AI Agent Engine.
func (v *VertexDeployer) DeployAgent(ctx context.Context, manifest AgentEngineManifest) error {
	// Agent Engine is regional, so the client must use the regional endpoint
	endpoint := fmt.Sprintf("%s-aiplatform.googleapis.com:443", manifest.Location)
	client, err := aiplatform.NewReasoningEngineClient(ctx, option.WithEndpoint(endpoint))
	if err != nil {
		return fmt.Errorf("creating Vertex AI client: %w", err)
	}
	defer client.Close()

	parent := fmt.Sprintf("projects/%s/locations/%s", v.config.ProjectID, manifest.Location)

	spec, err := v.buildAgentSpec(manifest)
	if err != nil {
		return fmt.Errorf("building agent spec: %w", err)
	}

	engine := &aiplatformpb.ReasoningEngine{
		DisplayName: manifest.DisplayName,
		Description: manifest.Description,
		Spec:        spec,
	}

	req := &aiplatformpb.CreateReasoningEngineRequest{
		Parent:          parent,
		ReasoningEngine: engine,
	}

	op, err := client.CreateReasoningEngine(ctx, req)
	if err != nil {
		return fmt.Errorf("creating reasoning engine: %w", err)
	}

	_, err = op.Wait(ctx)
	if err != nil {
		return fmt.Errorf("waiting for agent deployment: %w", err)
	}

	return nil
}
