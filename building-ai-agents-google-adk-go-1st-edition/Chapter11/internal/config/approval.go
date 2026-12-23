package config

import (
	"fmt"
	"os"
	"time"

	"gopkg.in/yaml.v3"
)

// ConfirmationRule defines when human confirmation is mandatory.
type ConfirmationRule struct {
	ActionType      string        `yaml:"action_type"`
	RequireApproval bool          `yaml:"require_approval"`
	Timeout         time.Duration `yaml:"timeout"`
	Approvers       []string      `yaml:"approvers"`
}

// UnmarshalYAML keeps the gate closed unless the file says require_approval: false.
func (r *ConfirmationRule) UnmarshalYAML(node *yaml.Node) error {
	type plain ConfirmationRule
	rule := plain{RequireApproval: true}
	if err := node.Decode(&rule); err != nil {
		return err
	}
	*r = ConfirmationRule(rule)
	return nil
}

// ApprovalConfig aggregates confirmation rules for the incident response domain.
type ApprovalConfig struct {
	Version        string             `yaml:"version"`
	Rules          []ConfirmationRule `yaml:"rules"`
	DefaultTimeout time.Duration      `yaml:"default_timeout"`
}

// LoadApprovalConfig reads the approval policy from a YAML file.
func LoadApprovalConfig(path string) (*ApprovalConfig, error) {
	data, err := os.ReadFile(path)
	if err != nil {
		return nil, fmt.Errorf("read approval config: %w", err)
	}
	var cfg ApprovalConfig
	if err := yaml.Unmarshal(data, &cfg); err != nil {
		return nil, fmt.Errorf("parse approval config: %w", err)
	}
	seen := make(map[string]bool)
	for _, rule := range cfg.Rules {
		if rule.ActionType == "" || seen[rule.ActionType] {
			return nil, fmt.Errorf("approval config: missing or repeated action_type %q", rule.ActionType)
		}
		seen[rule.ActionType] = true
	}
	return &cfg, nil
}

// RuleFor returns the rule for an action. An action without a rule requires
// approval and has no approvers, so a missing entry never opens the gate.
func (c *ApprovalConfig) RuleFor(actionType string) ConfirmationRule {
	rule := ConfirmationRule{ActionType: actionType, RequireApproval: true}
	for _, r := range c.Rules {
		if r.ActionType == actionType {
			rule = r
			break
		}
	}
	if rule.Timeout == 0 {
		rule.Timeout = c.DefaultTimeout
	}
	return rule
}
