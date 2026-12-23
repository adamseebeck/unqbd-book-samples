CREATE TABLE idempotency_keys (
    key        TEXT PRIMARY KEY,
    status     TEXT NOT NULL,
    expires_at TIMESTAMPTZ NOT NULL
);

-- For the cleanup job: DELETE FROM idempotency_keys WHERE expires_at < now();
CREATE INDEX idx_idempotency_expires ON idempotency_keys (expires_at);
