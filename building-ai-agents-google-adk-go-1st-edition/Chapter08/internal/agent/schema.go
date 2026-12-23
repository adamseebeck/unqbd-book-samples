package agent

// TriageSchema defines the expected JSON structure for model outputs.
// These tags document the schema for Go developers; the actual API constraints
// are configured in NewTriageAgent via llmagent.Config.OutputSchema.
type TriageSchema struct {
	Assessment string   `json:"assessment"`
	Severity   string   `json:"severity"`
	NextSteps  []string `json:"next_steps"`
}
