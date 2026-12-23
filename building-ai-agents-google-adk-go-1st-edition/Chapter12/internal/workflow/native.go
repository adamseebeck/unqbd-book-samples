package workflow

import (
	"google.golang.org/adk/v2/agent"
	"google.golang.org/adk/v2/agent/workflowagent"
	"google.golang.org/adk/v2/session"
	graph "google.golang.org/adk/v2/workflow"
)

// maxRefinements ends the loop even when the condition never does.
const maxRefinements = 5

// ContinueFunc reports whether severity needs another look, given the last assessment.
type ContinueFunc func(assessment string) bool

// BuildIncidentFlow composes the triage -> diagnostics -> refine -> comms flow
// as one ADK graph. The returned agent is safe to share across requests; state
// isolation comes from the session service.
func BuildIncidentFlow(
	classify, enrich agent.Agent,
	logs, metrics, deploys agent.Agent,
	reassess, draftComms agent.Agent,
	shouldKeepRefining ContinueFunc,
) (agent.Agent, error) {
	agents := []agent.Agent{classify, enrich, logs, metrics, deploys, reassess, draftComms}
	n := make([]graph.Node, len(agents))
	for i, a := range agents {
		node, err := graph.NewAgentNode(a, graph.NodeConfig{})
		if err != nil {
			return nil, err
		}
		n[i] = node
	}
	gather := graph.NewJoinNode("gather_diagnostics")
	check := newRefinementCheck(shouldKeepRefining)

	edges := graph.NewEdgeBuilder().
		// Sequence: classify, then enrich.
		Add(graph.Start, n[0]).
		Add(n[0], n[1]).
		// Parallel: three agents at once, joined before anything else runs.
		AddFanOut(n[1], n[2], n[3], n[4]).
		AddFanIn(gather, n[2], n[3], n[4]).
		// Loop: reassess until the check routes to the last agent.
		Add(gather, n[5]).
		Add(n[5], check).
		AddRoute(check, n[5], graph.StringRoute("again")).
		AddRoute(check, n[6], graph.StringRoute("done")).
		Build()

	return workflowagent.New(workflowagent.Config{
		Name:        "incident_flow",
		Description: "Triage, diagnostics, severity refinement, and communications.",
		Edges:       edges,
	})
}

// newRefinementCheck picks the edge that leaves the loop or repeats it.
func newRefinementCheck(keepGoing ContinueFunc) graph.Node {
	return graph.NewEmittingFunctionNode("refinement_check",
		func(ctx agent.Context, assessment string, emit func(*session.Event) error) (any, error) {
			// Keys that start with temp: last for one run only.
			round := 1
			if v, err := ctx.State().Get("temp:refinements"); err == nil {
				round = v.(int) + 1
			}

			event := session.NewEvent(ctx, ctx.InvocationID())
			event.Output = assessment
			event.Actions.StateDelta["temp:refinements"] = round
			event.Routes = []string{"done"}
			if round < maxRefinements && keepGoing(assessment) {
				event.Routes = []string{"again"}
			}
			return nil, emit(event)
		}, graph.NodeConfig{})
}
