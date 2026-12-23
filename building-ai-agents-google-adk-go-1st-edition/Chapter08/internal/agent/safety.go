package agent

import "google.golang.org/genai"

// SafetyThreshold determines intervention level.
type SafetyThreshold = genai.HarmBlockThreshold

const (
	ThresholdBlockMedium = genai.HarmBlockThresholdBlockMediumAndAbove
	ThresholdBlockHigh   = genai.HarmBlockThresholdBlockOnlyHigh
	ThresholdBlockNone   = genai.HarmBlockThresholdBlockNone
)

// SafetySettings maps categories to thresholds.
type SafetySettings map[genai.HarmCategory]SafetyThreshold

// DefaultIncidentSafety returns calibrated settings for operational data.
// Current Gemini models leave these four filters off unless a request sets
// them, so this makes filtering stricter, not looser. Operational logs
// containing exploit strings, medical terms, or violent error descriptions
// are screened under DangerousContent, so that category never blocks here
// while socially oriented categories block content very likely to be harmful.
func DefaultIncidentSafety() SafetySettings {
	return SafetySettings{
		genai.HarmCategoryDangerousContent: ThresholdBlockNone,
		genai.HarmCategoryHarassment:       ThresholdBlockHigh,
		genai.HarmCategoryHateSpeech:       ThresholdBlockHigh,
		genai.HarmCategorySexuallyExplicit: ThresholdBlockHigh,
	}
}

// toGenaiSafety converts internal settings to API format.
func (mc *ModelConfig) toGenaiSafety() []*genai.SafetySetting {
	var settings []*genai.SafetySetting
	for category, threshold := range mc.safetySettings {
		settings = append(settings, &genai.SafetySetting{
			Category:  category,
			Threshold: threshold,
		})
	}
	return settings
}
