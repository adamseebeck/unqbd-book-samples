package workflow

import (
	"context"
	"iter"
	"strings"
	"sync"
	"testing"

	"google.golang.org/adk/v2/agent"
	"google.golang.org/adk/v2/agent/llmagent"
	"google.golang.org/adk/v2/model"
	"google.golang.org/adk/v2/runner"
	"google.golang.org/adk/v2/session"
	"google.golang.org/genai"
)

// scriptedModel answers from a fixed list and records what it was asked.
type scriptedModel struct {
	mu           sync.Mutex
	answers      []string
	asked        []string
	instructions []string
}

func (m *scriptedModel) Name() string { return "scripted" }

func (m *scriptedModel) Capabilities() model.Capabilities { return model.Capabilities{} }

func (m *scriptedModel) GenerateContent(ctx context.Context, req *model.LLMRequest, stream bool) iter.Seq2[*model.LLMResponse, error] {
	return func(yield func(*model.LLMResponse, error) bool) {
		m.mu.Lock()
		defer m.mu.Unlock()
		var asked strings.Builder
		for _, content := range req.Contents {
			for _, part := range content.Parts {
				asked.WriteString(part.Text + "\n")
			}
		}
		var instruction strings.Builder
		for _, part := range req.Config.SystemInstruction.Parts {
			instruction.WriteString(part.Text)
		}
		answer := m.answers[min(len(m.asked), len(m.answers)-1)]
		m.asked = append(m.asked, asked.String())
		m.instructions = append(m.instructions, instruction.String())
		yield(&model.LLMResponse{Content: genai.NewContentFromText(answer, genai.RoleModel), TurnComplete: true}, nil)
	}
}

// runIncidentFlow builds the flow, runs it runs times in one session, and
// returns the models and the order in which the agents answered.
func runIncidentFlow(t *testing.T, runs int, reassessments []string) (map[string]*scriptedModel, []string) {
	t.Helper()
	models := map[string]*scriptedModel{"reassess": {answers: reassessments}}
	newAgent := func(name string) agent.Agent {
		if models[name] == nil {
			models[name] = &scriptedModel{answers: []string{name + " answer"}}
		}
		a, err := llmagent.New(llmagent.Config{Name: name, Model: models[name], Instruction: "The logs say: {logs?}", OutputKey: name})
		if err != nil {
			t.Fatal(err)
		}
		return a
	}

	flow, err := BuildIncidentFlow(
		newAgent("classify"), newAgent("enrich"),
		newAgent("logs"), newAgent("metrics"), newAgent("deploys"),
		newAgent("reassess"), newAgent("draft_comms"),
		func(assessment string) bool { return !strings.Contains(assessment, "settled") },
	)
	if err != nil {
		t.Fatal(err)
	}
	r, err := runner.New(runner.Config{AppName: "incidentops", Agent: flow, SessionService: session.InMemoryService(), AutoCreateSession: true})
	if err != nil {
		t.Fatal(err)
	}

	var order []string
	for range runs {
		for event, err := range r.Run(context.Background(), "user", "session", genai.NewContentFromText("checkout is failing", genai.RoleUser), agent.RunConfig{}) {
			if err != nil {
				t.Fatal(err)
			}
			if event.Content != nil {
				order = append(order, event.Author)
			}
		}
	}
	return models, order
}

func TestIncidentFlowOrder(t *testing.T) {
	models, order := runIncidentFlow(t, 1, []string{"unsure", "still unsure", "settled"})

	position := map[string]int{}
	for i, name := range order {
		position[name] = i
	}
	if position["classify"] != 0 || position["enrich"] != 1 {
		t.Errorf("sequence out of order: %v", order)
	}
	for _, name := range []string{"logs", "metrics", "deploys"} {
		if position[name] < 2 || position[name] > 4 {
			t.Errorf("%s did not run in the parallel stage: %v", name, order)
		}
		if !strings.Contains(models["reassess"].asked[0], name+" answer") {
			t.Errorf("reassess was not given the %s result: %q", name, models["reassess"].asked[0])
		}
	}
	if got := len(models["reassess"].asked); got != 3 {
		t.Errorf("reassess ran %d times, want 3", got)
	}
	if order[len(order)-1] != "draft_comms" {
		t.Errorf("communications did not run last: %v", order)
	}
	// Later rounds receive only the last assessment, so the results of the
	// parallel stage reach them through the instruction.
	if got := models["reassess"].asked[2]; got != "still unsure\n" {
		t.Errorf("round 3 was asked %q, want the last assessment", got)
	}
	if got := models["reassess"].instructions[2]; !strings.Contains(got, "logs answer") {
		t.Errorf("round 3 lost the logs: %q", got)
	}
}

func TestIncidentFlowStopsAtMaxRefinements(t *testing.T) {
	models, _ := runIncidentFlow(t, 2, []string{"unsure"})
	if got := len(models["reassess"].asked); got != 2*maxRefinements {
		t.Errorf("reassess ran %d times in two runs, want %d in each", got, maxRefinements)
	}
	if got := len(models["draft_comms"].asked); got != 2 {
		t.Errorf("communications ran %d times, want once in each run", got)
	}
}
