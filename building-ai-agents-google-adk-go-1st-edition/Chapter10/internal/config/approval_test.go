package config

import (
	"os"
	"path/filepath"
	"testing"
	"time"
)

func loadPolicy(t *testing.T, text string) (*ApprovalConfig, error) {
	t.Helper()
	path := filepath.Join(t.TempDir(), "approvals.yaml")
	if err := os.WriteFile(path, []byte(text), 0o600); err != nil {
		t.Fatal(err)
	}
	return LoadApprovalConfig(path)
}

func TestShippedPolicy(t *testing.T) {
	policy, err := LoadApprovalConfig("../../config/approvals.yaml")
	if err != nil {
		t.Fatal(err)
	}
	for action, timeout := range map[string]time.Duration{
		"rollback": 15 * time.Minute, "page": 5 * time.Minute,
		"customer_update": 10 * time.Minute, "database_migration": 15 * time.Minute,
	} {
		if rule := policy.RuleFor(action); !rule.RequireApproval || rule.Timeout != timeout || len(rule.Approvers) == 0 {
			t.Errorf("unexpected rule for %s: %+v", action, rule)
		}
	}
}

func TestGateStaysClosedUnlessThePolicyOpensIt(t *testing.T) {
	policy, err := loadPolicy(t, `
default_timeout: 7m
rules:
  - action_type: silent
    approvers: [alice]
  - action_type: misspelled
    require_aproval: false
  - action_type: open
    require_approval: false
`)
	if err != nil {
		t.Fatal(err)
	}
	for action, closed := range map[string]bool{"silent": true, "misspelled": true, "missing": true, "open": false} {
		rule := policy.RuleFor(action)
		if rule.RequireApproval != closed || rule.Timeout != 7*time.Minute {
			t.Errorf("%s: %+v, want closed = %t", action, rule, closed)
		}
	}
	if approvers := policy.RuleFor("missing").Approvers; len(approvers) != 0 {
		t.Errorf("an action without a rule has approvers: %v", approvers)
	}
}

func TestAmbiguousPolicyIsRefused(t *testing.T) {
	for _, text := range []string{
		"rules:\n  - action_type: page\n    require_approval: false\n  - action_type: page\n",
		"rules:\n  - require_approval: false\n",
		"rules: [",
	} {
		if policy, err := loadPolicy(t, text); err == nil {
			t.Errorf("accepted %q as %+v", text, policy)
		}
	}
}
