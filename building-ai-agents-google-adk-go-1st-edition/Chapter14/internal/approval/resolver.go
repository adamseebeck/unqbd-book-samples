package approval

import (
	"context"
	"errors"
	"fmt"
	"time"

	"incidentops/internal/domain"
)

// StoreConfirmationHandler applies decisions to an ApprovalStore. It keeps no
// state of its own, so any number of service instances can run it.
type StoreConfirmationHandler struct {
	store ApprovalStore
}

func NewStoreConfirmationHandler(store ApprovalStore) *StoreConfirmationHandler {
	return &StoreConfirmationHandler{store: store}
}

// Resolve returns a nil error only to the one caller whose decision was stored.
func (h *StoreConfirmationHandler) Resolve(ctx context.Context, approvalID string, approved bool, actor string, rationale string) (*domain.ApprovalRequest, error) {
	req, err := h.store.GetByID(ctx, approvalID)
	if err != nil {
		return nil, fmt.Errorf("fetching approval: %w", err)
	}
	if req.Status != domain.ApprovalStatusPending {
		return &req, ErrAlreadyResolved
	}

	now := time.Now().UTC()
	req.ResolvedAt = &now
	if now.After(req.ExpiresAt) {
		req.Status = domain.ApprovalStatusExpired
	} else {
		req.Status = domain.ApprovalStatusDenied
		if approved {
			req.Status = domain.ApprovalStatusApproved
		}
		req.ApprovedBy = actor
		req.Rationale = rationale
	}

	err = h.store.Update(ctx, req)
	if errors.Is(err, ErrAlreadyResolved) {
		// Another operator was faster: report that decision instead.
		stored, loadErr := h.store.GetByID(ctx, approvalID)
		if loadErr != nil {
			return nil, fmt.Errorf("fetching approval: %w", loadErr)
		}
		return &stored, ErrAlreadyResolved
	}
	if err != nil {
		return nil, fmt.Errorf("updating approval: %w", err)
	}
	if req.Status == domain.ApprovalStatusExpired {
		return &req, ErrApprovalExpired
	}
	return &req, nil
}
