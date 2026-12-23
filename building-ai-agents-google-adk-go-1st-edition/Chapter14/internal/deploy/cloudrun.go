package deploy

import (
	"context"
	"fmt"

	run "cloud.google.com/go/run/apiv2"
	"cloud.google.com/go/run/apiv2/runpb"
	"google.golang.org/api/option"
	"google.golang.org/grpc/codes"
	"google.golang.org/grpc/status"
)

// CloudRunServiceConfig defines service-specific deployment parameters.
type CloudRunServiceConfig struct {
	Concurrency    int32
	MaxInstances   int32
	MinInstances   int32
	Memory         string
	CPU            string
	ServiceAccount string
	EnvVars        map[string]string
	SecretRefs     map[string]string // env var name -> secret ID
}

// CloudRunDeployer handles deployment to Cloud Run.
type CloudRunDeployer struct {
	config   *GCPConfig
	imageURI string
}

// NewCloudRunDeployer creates a deployer for Cloud Run services.
func NewCloudRunDeployer(cfg *GCPConfig, imageURI string) *CloudRunDeployer {
	return &CloudRunDeployer{
		config:   cfg,
		imageURI: imageURI,
	}
}

func (d *CloudRunDeployer) buildEnvVars(cfg CloudRunServiceConfig) ([]*runpb.EnvVar, error) {
	var envs []*runpb.EnvVar

	for k, v := range cfg.EnvVars {
		envs = append(envs, &runpb.EnvVar{
			Name:   k,
			Values: &runpb.EnvVar_Value{Value: v},
		})
	}

	for envName, secretID := range cfg.SecretRefs {
		// Use Cloud Run's native Secret Manager integration (reference, not fetch)
		envs = append(envs, &runpb.EnvVar{
			Name: envName,
			Values: &runpb.EnvVar_ValueSource{
				ValueSource: &runpb.EnvVarSource{
					SecretKeyRef: &runpb.SecretKeySelector{
						Secret:  secretID,
						Version: "latest",
					},
				},
			},
		})
	}

	return envs, nil
}

// Deploy creates or updates a Cloud Run service with the specified configuration.
func (d *CloudRunDeployer) Deploy(ctx context.Context, serviceCfg CloudRunServiceConfig) error {
	client, err := run.NewServicesClient(ctx, option.WithQuotaProject(d.config.ProjectID))
	if err != nil {
		return fmt.Errorf("creating Cloud Run client: %w", err)
	}
	defer client.Close()

	parent := fmt.Sprintf("projects/%s/locations/%s", d.config.ProjectID, d.config.Region)
	serviceName := fmt.Sprintf("%s/services/%s", parent, d.config.ServiceName)

	envVars, err := d.buildEnvVars(serviceCfg)
	if err != nil {
		return fmt.Errorf("building environment variables: %w", err)
	}

	service := &runpb.Service{
		Name: serviceName,
		Template: &runpb.RevisionTemplate{
			Containers: []*runpb.Container{
				{
					Image: d.imageURI,
					Resources: &runpb.ResourceRequirements{
						Limits: map[string]string{
							"memory": serviceCfg.Memory,
							"cpu":    serviceCfg.CPU,
						},
						CpuIdle: true, // pay for the CPU only while requests run
					},
					Env: envVars,
					// Send no traffic until the server and its secrets are ready.
					StartupProbe: &runpb.Probe{
						ProbeType: &runpb.Probe_HttpGet{
							HttpGet: &runpb.HTTPGetAction{Path: "/health/ready"},
						},
						TimeoutSeconds:   5,
						PeriodSeconds:    10,
						FailureThreshold: 6,
					},
				},
			},
			ServiceAccount:                serviceCfg.ServiceAccount,
			MaxInstanceRequestConcurrency: serviceCfg.Concurrency,
			Scaling: &runpb.RevisionScaling{
				MinInstanceCount: serviceCfg.MinInstances,
				MaxInstanceCount: serviceCfg.MaxInstances,
			},
		},
	}

	// Attempt to get existing service to determine create vs update
	getReq := &runpb.GetServiceRequest{Name: serviceName}
	_, err = client.GetService(ctx, getReq)
	if err != nil && status.Code(err) != codes.NotFound {
		return fmt.Errorf("looking up service: %w", err)
	}

	if err != nil {
		// Service does not exist, create it
		createReq := &runpb.CreateServiceRequest{
			Parent:    parent,
			Service:   service,
			ServiceId: d.config.ServiceName,
		}
		op, err := client.CreateService(ctx, createReq)
		if err != nil {
			return fmt.Errorf("creating service: %w", err)
		}
		_, err = op.Wait(ctx)
		if err != nil {
			return fmt.Errorf("waiting for service creation: %w", err)
		}
	} else {
		// Service exists, update it
		updateReq := &runpb.UpdateServiceRequest{
			Service: service,
		}
		op, err := client.UpdateService(ctx, updateReq)
		if err != nil {
			return fmt.Errorf("updating service: %w", err)
		}
		_, err = op.Wait(ctx)
		if err != nil {
			return fmt.Errorf("waiting for service update: %w", err)
		}
	}

	return nil
}
