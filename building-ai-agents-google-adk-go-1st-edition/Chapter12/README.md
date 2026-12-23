# IncidentOps Copilot after Chapter 12

The service from Chapter 11 with tests that need no key, no network, and no database.

- `internal/testutil` holds the mocks: `MockModel` (takes the place of Gemini under a real ADK agent), `MockModelRunner`, `MockTool`, `MockA2AClient`, `MockWorkflowStore`, `MockApprovalStore`, `MockClock`, and `WorkflowTestHarness`, which combines them.
- The tests next to them run the parser, tool registry, YAML validator, workflow controller, resumption, and approval gate of the earlier chapters on these mocks.
- `internal/agent/triage_test.go` runs the triage service with its real agents and runners. Only the two models are mocks.

You need Go 1.26.12 or later. Run all tests from this folder:

    go test ./...

The expected error messages of the YAML tests are in `internal/testutil/testdata/errors`. After you change a message on purpose, write these files again and check the difference before you commit it.

PowerShell:

    $env:UPDATE_GOLDEN="true"; go test ./internal/testutil; Remove-Item Env:UPDATE_GOLDEN

Bash:

    UPDATE_GOLDEN=true go test ./internal/testutil

The race detector (`go test -race ./...`) needs cgo and a C compiler on Windows, and it does not run on Windows with an ARM processor.

The service starts as in Chapter 11 and has the same settings:

    go run ./cmd/incidentops

    curl -X POST http://localhost:8080/api/v1/alerts \
      -H "Content-Type: application/json" \
      -d '{"incident":{"id":"inc-1","title":"Checkout failing","affected_service":"checkout-api","severity":3},"alert":{"id":"alert-001","summary":"5xx above 20 percent","service_name":"checkout-api","severity":3}}'
