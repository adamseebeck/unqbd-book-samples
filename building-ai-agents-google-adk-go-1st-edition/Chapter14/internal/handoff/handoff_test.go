package handoff

import (
	"context"
	"iter"
	"net/http/httptest"
	"strings"
	"testing"

	"google.golang.org/adk/v2/agent"
	"google.golang.org/adk/v2/model"
	"google.golang.org/adk/v2/runner"
	"google.golang.org/adk/v2/session"
	"google.golang.org/genai"
)

// echoAgent is an ADK agent that needs no model.
func echoAgent(t *testing.T) agent.Agent {
	t.Helper()
	a, err := agent.New(agent.Config{
		Name:        "echo_agent",
		Description: "Repeats what it is told.",
		Run: func(ctx agent.InvocationContext) iter.Seq2[*session.Event, error] {
			return func(yield func(*session.Event, error) bool) {
				ev := session.NewEvent(ctx, ctx.InvocationID())
				ev.Author = ctx.Agent().Name()
				ev.LLMResponse = model.LLMResponse{
					Content: genai.NewContentFromText("heard: "+ctx.UserContent().Parts[0].Text, genai.RoleModel),
				}
				yield(ev, nil)
			}
		},
	})
	if err != nil {
		t.Fatal(err)
	}
	return a
}

// ask runs an agent once and returns the text of its answer.
func ask(t *testing.T, a agent.Agent, question string) (string, error) {
	t.Helper()
	sessions := session.InMemoryService()
	r, err := runner.New(runner.Config{AppName: "test", Agent: a, SessionService: sessions, AutoCreateSession: true})
	if err != nil {
		t.Fatal(err)
	}
	var answer strings.Builder
	msg := genai.NewContentFromText(question, genai.RoleUser)
	for ev, err := range r.Run(context.Background(), "user", "session", msg, agent.RunConfig{}) {
		if err != nil {
			return "", err
		}
		if ev.Content == nil {
			continue
		}
		for _, part := range ev.Content.Parts {
			answer.WriteString(part.Text)
		}
	}
	return answer.String(), nil
}

func TestADKAgentOverA2A(t *testing.T) {
	const token = "test-token"
	srv := httptest.NewUnstartedServer(nil)
	baseURL := "http://" + srv.Listener.Addr().String()
	srv.Config.Handler = ServeADKAgent(baseURL, token, echoAgent(t))
	srv.Start()
	defer srv.Close()

	remote, err := NewRemoteAgent("remote_echo", "Repeats what it is told.", baseURL, token)
	if err != nil {
		t.Fatal(err)
	}
	answer, err := ask(t, remote, "Checkout is down")
	if err != nil {
		t.Fatal(err)
	}
	if answer != "heard: Checkout is down" {
		t.Errorf("answer = %q", answer)
	}

	intruder, err := NewRemoteAgent("remote_echo", "Repeats what it is told.", baseURL, "wrong")
	if err != nil {
		t.Fatal(err)
	}
	if answer, err := ask(t, intruder, "Checkout is down"); err == nil {
		t.Errorf("a wrong token got an answer: %q", answer)
	}
	if _, err := SendHandoff(context.Background(), baseURL, "wrong", map[string]any{"id": "INC-42"}); err == nil {
		t.Error("a wrong token was accepted")
	}
}
