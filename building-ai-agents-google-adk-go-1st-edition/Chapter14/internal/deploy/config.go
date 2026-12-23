package deploy

import (
	"fmt"
)

// DeploymentTarget identifies the GCP compute platform for agent deployment.
type DeploymentTarget int

const (
	TargetCloudRun DeploymentTarget = iota
	TargetVertexAI
	TargetGKE
)

// GCPConfig holds project-level configuration shared across all deployment targets.
type GCPConfig struct {
	ProjectID   string
	Region      string
	Zone        string
	Target      DeploymentTarget
	ServiceName string
}

// NewGCPConfig validates and returns a GCP configuration.
func NewGCPConfig(projectID, region, serviceName string, target DeploymentTarget) (*GCPConfig, error) {
	if projectID == "" {
		return nil, fmt.Errorf("projectID is required")
	}
	if region == "" {
		return nil, fmt.Errorf("region is required")
	}
	if serviceName == "" {
		return nil, fmt.Errorf("serviceName is required")
	}

	return &GCPConfig{
		ProjectID:   projectID,
		Region:      region,
		ServiceName: serviceName,
		Target:      target,
	}, nil
}
