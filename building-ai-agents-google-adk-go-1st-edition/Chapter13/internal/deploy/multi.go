package deploy

import (
	"context"
	"fmt"
)

// MultiTargetDeployer orchestrates deployment across Cloud Run, Vertex AI, and GKE.
type MultiTargetDeployer struct {
	config   *GCPConfig
	cloudRun *CloudRunDeployer
	vertex   *VertexDeployer
	builder  ImageBuilder
}

// NewMultiTargetDeployer creates an orchestrator with all platform deployers.
func NewMultiTargetDeployer(
	cfg *GCPConfig,
	builder ImageBuilder,
	imageURI string,
) *MultiTargetDeployer {
	return &MultiTargetDeployer{
		config:   cfg,
		cloudRun: NewCloudRunDeployer(cfg, imageURI),
		vertex:   NewVertexDeployer(cfg),
		builder:  builder,
	}
}

// DeployTo executes deployment to the specified target.
func (m *MultiTargetDeployer) DeployTo(ctx context.Context, target DeploymentTarget, spec interface{}) error {
	switch target {
	case TargetCloudRun:
		cloudRunSpec, ok := spec.(CloudRunServiceConfig)
		if !ok {
			return fmt.Errorf("invalid spec for Cloud Run: expected CloudRunServiceConfig")
		}
		return m.cloudRun.Deploy(ctx, cloudRunSpec)

	case TargetVertexAI:
		vertexSpec, ok := spec.(AgentEngineManifest)
		if !ok {
			return fmt.Errorf("invalid spec for Vertex AI: expected AgentEngineManifest")
		}
		return m.vertex.DeployAgent(ctx, vertexSpec)

	case TargetGKE:
		gkeSpec, ok := spec.(K8sDeploymentSpec)
		if !ok {
			return fmt.Errorf("invalid spec for GKE: expected K8sDeploymentSpec")
		}
		// Connect to a cluster only when one is needed
		gke, err := NewGKEDeployer(m.config)
		if err != nil {
			return fmt.Errorf("initializing GKE deployer: %w", err)
		}
		return gke.Deploy(ctx, gkeSpec)

	default:
		return fmt.Errorf("unknown deployment target: %v", target)
	}
}

// BuildAndDeploy builds the container image then deploys to the target.
func (m *MultiTargetDeployer) BuildAndDeploy(ctx context.Context, cfg *GCPConfig, containerSpec ContainerSpec, targetSpec interface{}) error {
	imageURI, err := m.builder.Build(ctx, containerSpec)
	if err != nil {
		return fmt.Errorf("building image: %w", err)
	}

	// Update image URI in target spec based on type
	switch spec := targetSpec.(type) {
	case CloudRunServiceConfig:
		m.cloudRun.imageURI = imageURI
	case K8sDeploymentSpec:
		spec.ImageURI = imageURI
		targetSpec = spec
	case AgentEngineManifest:
		spec.ImageURI = imageURI
		targetSpec = spec
	}

	return m.DeployTo(ctx, cfg.Target, targetSpec)
}
