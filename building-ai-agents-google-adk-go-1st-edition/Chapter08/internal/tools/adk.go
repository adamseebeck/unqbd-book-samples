package tools

import (
	"encoding/json"
	"fmt"
	"log"
	"sort"

	"github.com/google/jsonschema-go/jsonschema"
	"google.golang.org/adk/v2/agent"
	"google.golang.org/adk/v2/tool"
	"google.golang.org/adk/v2/tool/functiontool"
)

// ToADK adapts a Tool to the tool.Tool interface that llmagent.Config.Tools expects.
func ToADK(t Tool) (tool.Tool, error) {
	raw, err := json.Marshal(t.Parameters())
	if err != nil {
		return nil, fmt.Errorf("encoding schema for %s: %w", t.Name(), err)
	}
	var schema jsonschema.Schema
	if err := json.Unmarshal(raw, &schema); err != nil {
		return nil, fmt.Errorf("invalid schema for %s: %w", t.Name(), err)
	}

	return functiontool.New(functiontool.Config{
		Name:        t.Name(),
		Description: t.Description(),
		InputSchema: &schema,
	}, func(ctx agent.Context, args map[string]any) (map[string]any, error) {
		params, err := json.Marshal(args)
		if err != nil {
			return nil, err
		}
		result, err := t.Execute(ctx, params)
		if err != nil {
			log.Printf("tool %s failed: %v", t.Name(), err)
			// ADK gives this text to the model as the tool's answer, so say what to do next.
			return nil, fmt.Errorf("%s failed: %w; correct the arguments, or go on and say this data is missing", t.Name(), err)
		}

		// ADK returns tool results to the model as a JSON object.
		data, err := json.Marshal(result)
		if err != nil {
			return nil, err
		}
		var out map[string]any
		if err := json.Unmarshal(data, &out); err != nil {
			return nil, fmt.Errorf("tool %s must return a JSON object: %w", t.Name(), err)
		}
		return out, nil
	})
}

// ADKTools adapts every registered tool, sorted by name so requests are repeatable.
func (r *Registry) ADKTools() ([]tool.Tool, error) {
	list := r.List()
	sort.Slice(list, func(i, j int) bool { return list[i].Name() < list[j].Name() })

	adkTools := make([]tool.Tool, 0, len(list))
	for _, t := range list {
		adapted, err := ToADK(t)
		if err != nil {
			return nil, err
		}
		adkTools = append(adkTools, adapted)
	}
	return adkTools, nil
}
