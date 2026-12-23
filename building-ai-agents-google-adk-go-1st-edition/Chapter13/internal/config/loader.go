package config

import (
	"bytes"
	"context"
	"fmt"
	"os"
	"path/filepath"

	"gopkg.in/yaml.v3"
)

// ConfigLoader reads agent definitions from the filesystem.
type ConfigLoader struct {
	basePath string
}

// NewConfigLoader creates a loader for the specified configuration directory.
// The basePath should point to the directory containing agent YAML files.
func NewConfigLoader(basePath string) *ConfigLoader {
	return &ConfigLoader{
		basePath: basePath,
	}
}

// Load reads and parses a single agent configuration file.
// The name parameter corresponds to the filename without extension.
func (cl *ConfigLoader) Load(ctx context.Context, name string) (*AgentDefinition, error) {
	if ctx.Err() != nil {
		return nil, ctx.Err()
	}

	path := filepath.Join(cl.basePath, fmt.Sprintf("%s.yaml", name))

	data, err := os.ReadFile(path)
	if err != nil {
		return nil, fmt.Errorf("failed to read config file %s: %w", path, err)
	}

	// KnownFields rejects keys that are not in the schema, such as a misspelled name.
	var def AgentDefinition
	decoder := yaml.NewDecoder(bytes.NewReader(data))
	decoder.KnownFields(true)
	if err := decoder.Decode(&def); err != nil {
		return nil, fmt.Errorf("failed to parse YAML for %s: %w", name, err)
	}

	if def.Name == "" {
		def.Name = name // Default to filename if not specified
	}

	return &def, nil
}

// List returns all available agent configuration names in the base directory.
func (cl *ConfigLoader) List() ([]string, error) {
	entries, err := os.ReadDir(cl.basePath)
	if err != nil {
		return nil, fmt.Errorf("failed to read config directory: %w", err)
	}

	var names []string
	for _, entry := range entries {
		if entry.IsDir() {
			continue
		}
		if filepath.Ext(entry.Name()) == ".yaml" {
			names = append(names, entry.Name()[:len(entry.Name())-5])
		}
	}
	return names, nil
}
