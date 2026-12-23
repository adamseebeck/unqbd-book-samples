package handoff

import (
	"context"
	"fmt"

	"github.com/a2aproject/a2a-go/v2/a2a"
	"github.com/a2aproject/a2a-go/v2/a2aclient"
	"github.com/a2aproject/a2a-go/v2/a2aclient/agentcard"
)

// SendHandoff hands work to the agent at baseURL using the official A2A client.
// It reads the agent's card first, so the caller never hardcodes the endpoint.
func SendHandoff(ctx context.Context, baseURL, token string, payload map[string]any) (*a2a.Task, error) {
	card, err := agentcard.DefaultResolver.Resolve(ctx, baseURL)
	if err != nil {
		return nil, fmt.Errorf("resolve agent card: %w", err)
	}

	client, err := a2aclient.NewFromCard(ctx, card)
	if err != nil {
		return nil, fmt.Errorf("create a2a client: %w", err)
	}
	defer client.Destroy()

	ctx = a2aclient.AttachServiceParams(ctx, a2aclient.ServiceParams{"Authorization": {"Bearer " + token}})
	msg := a2a.NewMessage(a2a.MessageRoleUser, a2a.NewDataPart(payload))
	result, err := client.SendMessage(ctx, &a2a.SendMessageRequest{Message: msg})
	if err != nil {
		return nil, fmt.Errorf("send to %s: %w", card.Name, err)
	}

	task, ok := result.(*a2a.Task)
	if !ok {
		return nil, fmt.Errorf("agent %s replied with a message, not a task", card.Name)
	}
	return task, nil
}
