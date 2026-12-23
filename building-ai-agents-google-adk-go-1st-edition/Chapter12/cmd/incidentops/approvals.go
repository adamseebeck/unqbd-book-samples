package main

import (
	"context"
	"database/sql"
	"errors"
	"fmt"
	"log"
	"net/http"
	"os"
	"time"

	"github.com/lib/pq"

	"incidentops/internal/approval"
	"incidentops/internal/config"
	"incidentops/internal/controller"
)

// registerApprovals adds the approval routes when DATABASE_URL is set.
func registerApprovals(mux *http.ServeMux) error {
	databaseURL := os.Getenv("DATABASE_URL")
	if databaseURL == "" {
		log.Println("Approval routes are off: DATABASE_URL is not set")
		return nil
	}

	operators, err := approval.LoadOperatorTokens(os.Getenv("OPERATOR_TOKENS"))
	if err != nil {
		return fmt.Errorf("OPERATOR_TOKENS: %w", err)
	}
	policy, err := config.LoadApprovalConfig("./config/approvals.yaml")
	if err != nil {
		return err
	}

	connector, err := pq.NewConnector(databaseURL)
	if err != nil {
		return errors.New("DATABASE_URL is not valid") // the cause may repeat the password
	}
	db := sql.OpenDB(connector)
	ctx, cancel := context.WithTimeout(context.Background(), 5*time.Second)
	defer cancel()
	if err := db.PingContext(ctx); err != nil {
		return fmt.Errorf("connecting to the database: %w", err)
	}

	controller.NewApprovalController(db, operators, policy).RegisterRoutes(mux)
	return nil
}
