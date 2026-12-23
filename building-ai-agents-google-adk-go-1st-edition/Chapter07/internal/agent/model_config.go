package agent

import (
	"fmt"
	"google.golang.org/genai"
)

// ModelVariant identifies specific Gemini model configurations.
type ModelVariant string

const (
	Gemini3Flash ModelVariant = "gemini-3.8-flash"
	Gemini3Pro   ModelVariant = "gemini-3.1-pro-preview"
)

// GenerationParameters controls reasoning effort and output bounds.
type GenerationParameters struct {
	ThinkingLevel    genai.ThinkingLevel
	MaxOutputTokens  int32
	ResponseMIMEType string
}

// ModelConfig encapsulates complete model configuration.
type ModelConfig struct {
	variant          ModelVariant
	generationParams *GenerationParameters
	safetySettings   SafetySettings
}

// NewModelConfig initializes a builder for the specified variant.
func NewModelConfig(variant ModelVariant) *ModelConfig {
	return &ModelConfig{variant: variant}
}

// WithGeneration sets generation parameters via builder pattern.
func (mc *ModelConfig) WithGeneration(params GenerationParameters) *ModelConfig {
	mc.generationParams = &params
	return mc
}

// WithSafety sets safety thresholds via builder pattern.
func (mc *ModelConfig) WithSafety(settings SafetySettings) *ModelConfig {
	mc.safetySettings = settings
	return mc
}

// BuildGenerationConfig validates and converts to genai type.
func (mc *ModelConfig) BuildGenerationConfig() (*genai.GenerateContentConfig, error) {
	if mc.generationParams == nil {
		return nil, fmt.Errorf("generation parameters not configured")
	}
	p := mc.generationParams
	cfg := &genai.GenerateContentConfig{
		MaxOutputTokens:  p.MaxOutputTokens,
		ResponseMIMEType: p.ResponseMIMEType,
		SafetySettings:   mc.toGenaiSafety(),
	}
	switch p.ThinkingLevel {
	case "": // keep the default of the model
	case genai.ThinkingLevelLow, genai.ThinkingLevelMedium, genai.ThinkingLevelHigh:
		cfg.ThinkingConfig = &genai.ThinkingConfig{ThinkingLevel: p.ThinkingLevel}
	default:
		return nil, fmt.Errorf("unsupported thinking level: %s", p.ThinkingLevel)
	}
	return cfg, nil
}
