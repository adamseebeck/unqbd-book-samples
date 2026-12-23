package cloud

import (
	"context"
	"fmt"

	secretmanager "cloud.google.com/go/secretmanager/apiv1"
	"cloud.google.com/go/secretmanager/apiv1/secretmanagerpb"
)

// SecretProvider abstracts secret retrieval for testing and multi-cloud portability.
type SecretProvider interface {
	FetchSecret(ctx context.Context, secretID string) (string, error)
}

// GCPSecretManager implements SecretProvider using Google Cloud Secret Manager.
type GCPSecretManager struct {
	client    *secretmanager.Client
	projectID string
}

// NewGCPSecretManager creates a secret manager client bound to a project.
func NewGCPSecretManager(ctx context.Context, projectID string) (*GCPSecretManager, error) {
	client, err := secretmanager.NewClient(ctx)
	if err != nil {
		return nil, fmt.Errorf("creating secret manager client: %w", err)
	}

	return &GCPSecretManager{
		client:    client,
		projectID: projectID,
	}, nil
}

// FetchSecret retrieves the latest version of a secret by its ID.
func (s *GCPSecretManager) FetchSecret(ctx context.Context, secretID string) (string, error) {
	name := fmt.Sprintf("projects/%s/secrets/%s/versions/latest", s.projectID, secretID)

	req := &secretmanagerpb.AccessSecretVersionRequest{
		Name: name,
	}

	result, err := s.client.AccessSecretVersion(ctx, req)
	if err != nil {
		return "", fmt.Errorf("accessing secret %s: %w", secretID, err)
	}

	return string(result.Payload.Data), nil
}
