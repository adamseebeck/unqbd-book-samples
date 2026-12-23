CREATE TABLE workflow_states (
    id         TEXT PRIMARY KEY,
    state      TEXT NOT NULL,
    updated_at TIMESTAMPTZ NOT NULL
);

CREATE TABLE approval_requests (
    id           TEXT PRIMARY KEY,
    workflow_id  TEXT NOT NULL,
    step_name    TEXT NOT NULL,
    action_type  TEXT NOT NULL,
    status       TEXT NOT NULL CHECK (status IN ('pending', 'approved', 'denied', 'expired')),
    requested_by TEXT NOT NULL,
    approved_by  TEXT NOT NULL,
    rationale    TEXT NOT NULL,
    trace_id     TEXT NOT NULL,
    span_id      TEXT NOT NULL,
    created_at   TIMESTAMPTZ NOT NULL,
    expires_at   TIMESTAMPTZ NOT NULL,
    resolved_at  TIMESTAMPTZ,
    incident_id  TEXT NOT NULL,
    service_name TEXT NOT NULL,
    UNIQUE (workflow_id, step_name)
);

CREATE TABLE audit_events (
    id        TEXT PRIMARY KEY,
    timestamp TIMESTAMPTZ NOT NULL,
    type      TEXT NOT NULL,
    actor     TEXT NOT NULL,
    action    TEXT NOT NULL,
    resource  TEXT NOT NULL,
    outcome   TEXT NOT NULL,
    rationale TEXT NOT NULL,
    trace_id  TEXT NOT NULL,
    metadata  JSONB NOT NULL
);
