package config

import (
	"fmt"
	"os"
)

type ADKConfig struct {
	ProjectID   string
	Location    string
	APIKey      string
	UseVertexAI bool
}

type Environment string

const (
	EnvironmentDevelopment Environment = "development"
	EnvironmentProduction  Environment = "production"
)

func NewADKConfig() *ADKConfig {
	return &ADKConfig{
		ProjectID:   os.Getenv("GOOGLE_CLOUD_PROJECT"),
		Location:    os.Getenv("GOOGLE_CLOUD_LOCATION"),
		APIKey:      os.Getenv("GOOGLE_API_KEY"),
		UseVertexAI: os.Getenv("GOOGLE_GENAI_USE_VERTEXAI") == "true",
	}
}

func (c *ADKConfig) Validate() error {
	if c.UseVertexAI {
		if c.ProjectID == "" {
			return fmt.Errorf("GOOGLE_CLOUD_PROJECT is required when using Vertex AI")
		}
		if c.Location == "" {
			return fmt.Errorf("GOOGLE_CLOUD_LOCATION is required when using Vertex AI")
		}
	} else {
		if c.APIKey == "" {
			return fmt.Errorf("GOOGLE_API_KEY is required when using Google AI Studio")
		}
	}
	return nil
}
