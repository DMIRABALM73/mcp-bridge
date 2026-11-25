-- Migration 0001 (spec 007). Shared by the C# and Node stacks. Forward-only.
PRAGMA journal_mode = WAL;

CREATE TABLE IF NOT EXISTS schema_version (version INTEGER NOT NULL PRIMARY KEY, applied_at TEXT NOT NULL);

CREATE TABLE IF NOT EXISTS config (key TEXT PRIMARY KEY, value TEXT NOT NULL, updated_at TEXT NOT NULL);

CREATE TABLE IF NOT EXISTS nodes (
  node_id TEXT PRIMARY KEY, deployment_id TEXT NOT NULL, role TEXT NOT NULL,
  current_pin BLOB, next_pin BLOB, trust_level INTEGER NOT NULL DEFAULT 0, updated_at TEXT NOT NULL);

-- Public keys only: never a secret (FR-001-09, FR-007-08).
CREATE TABLE IF NOT EXISTS api_keys (
  key_id TEXT PRIMARY KEY, node_id TEXT NOT NULL, public_key BLOB NOT NULL, scopes INTEGER NOT NULL,
  valid_from TEXT NOT NULL, valid_until TEXT NOT NULL, revoked_at TEXT);
CREATE INDEX IF NOT EXISTS ix_api_keys_node ON api_keys(node_id);

CREATE TABLE IF NOT EXISTS endpoints (
  endpoint_id TEXT PRIMARY KEY, alias TEXT UNIQUE, display_label TEXT NOT NULL, kind TEXT NOT NULL,
  allowed_clients TEXT NOT NULL, allowed_reverse TEXT NOT NULL DEFAULT '[]', owner_node_id TEXT NOT NULL);

CREATE TABLE IF NOT EXISTS ip_approvals (
  approval_id TEXT PRIMARY KEY, node_id TEXT NOT NULL, family INTEGER NOT NULL, network BLOB NOT NULL, prefix_len INTEGER NOT NULL,
  status TEXT NOT NULL, claimed_address TEXT, reason TEXT, requested_at TEXT NOT NULL,
  decided_by TEXT, decided_at TEXT, expires_at TEXT);
CREATE INDEX IF NOT EXISTS ix_ip_approvals_node ON ip_approvals(node_id, status);

CREATE TABLE IF NOT EXISTS sessions (
  session_id TEXT PRIMARY KEY, channel_name TEXT, local_node TEXT, peer_node TEXT, endpoint_alias TEXT,
  opened_at TEXT NOT NULL, closed_at TEXT, close_reason TEXT);

CREATE TABLE IF NOT EXISTS events (
  id INTEGER PRIMARY KEY AUTOINCREMENT, ts TEXT NOT NULL, level TEXT NOT NULL, event TEXT NOT NULL,
  node_id TEXT, peer_node_id TEXT, session_id TEXT, channel_name TEXT, ip TEXT, code TEXT, detail TEXT, prev_hash TEXT);
CREATE INDEX IF NOT EXISTS ix_events_ts ON events(ts);
CREATE INDEX IF NOT EXISTS ix_events_session ON events(session_id);
CREATE INDEX IF NOT EXISTS ix_events_event ON events(event, ts);

CREATE TABLE IF NOT EXISTS audit (
  id TEXT PRIMARY KEY, at TEXT NOT NULL, operator_id TEXT NOT NULL, action TEXT NOT NULL, target TEXT NOT NULL,
  origin TEXT NOT NULL, detail TEXT NOT NULL, signature BLOB NOT NULL, prev_hash TEXT NOT NULL);

CREATE TABLE IF NOT EXISTS audit_chain (day TEXT PRIMARY KEY, last_hash TEXT NOT NULL, checkpoint_signature BLOB);

INSERT OR IGNORE INTO schema_version(version, applied_at) VALUES (1, strftime('%Y-%m-%dT%H:%M:%fZ', 'now'));
