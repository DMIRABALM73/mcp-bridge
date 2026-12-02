# Feature spec: Logging and storage

Feature: `007-logging-storage` · Status: Draft · Milestone: M1 · Owner: David · Created: 2026-11-25
Bounded contexts: Operations · Protocol: [mcpbridge-protocol-v0.3](../../docs/protocol/mcpbridge-protocol-v0.3.md)

## Summary

Every node logs all protocol events to daily JSON-lines files capped at 5 MB, chained with an HMAC, and keeps configuration plus a long-term copy of the logs in a local SQLite database. Payloads are never logged by the bridge.

## User stories

### US1 - All events in daily files (P1)

An operator can read every protocol event of a day in one or more 5 MB files.

**Independent test:** Generate more than 5 MB of events in a day and check rolling to `-002`.

**Acceptance scenarios**

1. Given a file reaching 5 MB, when the next event is written, then it goes to the next `NNN` file the same day.
2. Given 00:00 UTC, then a new day file starts.

### US2 - Tamper-evident chain (P1)

Editing a log line is detectable.

**Independent test:** Change one line and run the verifier.

**Acceptance scenarios**

1. Given a modified line, when the chain is verified, then the first broken line is reported.
2. Given a day end, then a signed checkpoint is sent to the peer node.
3. Given an event older than 30 days whose clear `ip` was erased, when the chain is verified, then it verifies; and given a changed field in that row, then the first broken line is reported.

### US3 - Long-term storage and retention (P2)

Closed files are imported into SQLite and pruned on schedule; the clear IP of an event is erased after 30 days and its `ip_ref` stays.

**Independent test:** Import a day, advance the clock and check pruning, the erasure of clear IPs and chain verification.

**Acceptance scenarios**

1. Given a closed file, when imported, then events are queryable by time, node, session and event, and the file is deleted after 14 days.
2. Given events older than 30 days, then their clear IPs are erased and their `ip_ref` is unchanged.

### US4 - Secrets never in the database (P1)

Private keys live only in DPAPI, the OS keychain or a service-only key file.

**Independent test:** Scan the database and logs for key material in tests.

**Acceptance scenarios**

1. Given any node, then SQLite holds only public keys and no secrets.

## Edge cases

- Disk full: logging switches to stderr and the node raises an alert; protocol keeps running. [ASSUMPTION]
- Native SQLite blocked on a shared host: `node:sqlite`, then `sql.js`, then files only.
- Two processes try to write: single writer enforced with a lock file.
- The key of `ip_ref` is lost: references can no longer be matched to an address, and the chain still verifies, since its key is separate. [ASSUMPTION]

## Functional requirements

| Id | Requirement |
|---|---|
| FR-007-01 | Every node MUST log all events in the events table of the protocol to `mcpbridge-<node_id>-YYYYMMDD-NNN.jsonl`, rolling at 5 MB and at 00:00 UTC. |
| FR-007-02 | Each line MUST be one JSON object with `ts`, `level`, `event`, `node_id`, `peer_node_id`, `session_id`, `channel_name`, `ip_ref`, `code`, `detail`, `prev_hash`, and `ip`, the clear address (FR-007-12). |
| FR-007-03 | `prev_hash` MUST be an HMAC-SHA256 of the previous line without its `ip` field, keyed from the OS secret store, and a signed daily checkpoint SHOULD be sent to the peer node. |
| FR-007-04 | Logs are diagnostic data. The bridge MUST NOT log payloads; endpoints MUST log payload metadata only unless an operator enables redacted payload logging locally. Request content, prompts included, MUST NOT enter long-term logs, and result content MUST NOT enter any log or long-term storage (spec 005, FR-005-49). |
| FR-007-05 | Closed files MUST be imported into SQLite, kept on disk for `log_file_retention_days` (14) and then deleted. |
| FR-007-06 | SQLite MUST run in WAL mode with tables `config`, `nodes`, `api_keys`, `endpoints`, `ip_approvals`, `sessions`, `events`, `audit_chain`, a schema version table and forward-only migrations. |
| FR-007-07 | Events MUST be pruned after `log_db_retention_days` (365). The clear `ip` of an event MUST be erased from the database after 30 days, and its `ip_ref` MUST stay. |
| FR-007-08 | Private keys MUST NOT be stored in SQLite; they live in DPAPI, the OS keychain, or a key file readable only by the service account. |
| FR-007-09 | Nightly `VACUUM INTO` backups SHOULD be made. |
| FR-007-10 | On shared hosts SQLite and log files MUST be encrypted at rest, or hold metadata only. |
| FR-007-11 | Redacted payload logging MUST be off unless the user requires it. What it records MUST be erased after `payload_log_retention_days`, 29 by default and set by the user to at most 90, from log files, the database and backups alike. Payload content MUST be kept apart from the chained log line, which holds only a keyed hash of it, so that erasing it leaves the chain verifiable. |
| FR-007-12 | `ip_ref` MUST be an HMAC-SHA256 of the normalised address, or of the prefix for an event about an approval, keyed from the OS secret store with a key other than the chain key. `prev_hash` MUST cover `ip_ref` and MUST NOT cover `ip`. |
| FR-007-13 | After the clear `ip` is erased, chain verification MUST still succeed for an unchanged row, and MUST still report a row in which any other field was changed. |
| FR-007-14 | `ip_approvals` MUST keep the clear prefix while the approval is pending or approved, and MUST erase it 30 days after the approval is denied, expired or revoked **[ASSUMPTION]**. A signed audit entry for an approval MUST name the prefix by `ip_ref` and its length **[ASSUMPTION]**. |

## Key entities

- **LogEvent:** the JSON line, with `ip_ref` in the chained text and the clear `ip` beside it.
- **AuditChainCheckpoint:** day, last hash, signature.
- **RetentionPolicy:** file days, DB days, erase the clear IP after.

## Success criteria

| Id | Measure |
|---|---|
| SC-007-01 | Chain verification detects 100% of single-line edits in tests. |
| SC-007-02 | Import of a 5 MB file completes in under 2 s. [ASSUMPTION] |
| SC-007-03 | In tests at 29 and at 31 days: the clear IP is present and matches `ip_ref` at 29 days and absent at 31; the chain verifies at both; a one-field edit is reported at both (100%). |

## Open questions

- [ASSUMPTION] Day roll at UTC (current) vs local time.
- [NEEDS CLARIFICATION] FR-007-02, 03, 07 and 12 to 14 and the changes in the normative copy below depend on [ADR 0034](../../docs/adr/0034-ip-pseudonymisation-keeps-the-log-chain-verifiable.md), which is **Proposed**. If it is not accepted, they revert to ADR 0008 as it stood.
- [NEEDS CLARIFICATION] Should the clear prefix of a revoked approval be erased at once instead of after 30 days (FR-007-14)?
- [NEEDS CLARIFICATION] Should a signed approval name the clear prefix, accepting that it cannot be verified once the prefix is erased (FR-007-14)?
- [NEEDS CLARIFICATION] Does the key of `ip_ref` rotate, and what happens to old references when it does (FR-007-12)?
- Spec 002 owns `IpApproval`. It needs a requirement that points to FR-007-14 once the ADR is accepted.

## Normative source (protocol v0.3, verbatim)

> Copied from `docs/protocol/mcpbridge-protocol-v0.3.md`. If they differ, the protocol doc wins and this copy must be refreshed.

### Logging and storage

Every node logs all protocol events to daily JSON-lines files capped at 5 MB, and keeps configuration plus a long-term copy of the logs in a local SQLite database. Payloads are never logged by the bridge, which cannot read them; endpoints log payload metadata only, unless an operator turns on redacted payload logging locally.

Logs are diagnostic data. Request content, prompts included, never enters long-term logs. Result content is never written to a node's logs or long-term storage, even with redacted payload logging on. No bridge component keeps a result beyond delivery; saving one is the task of the user's own application (see Minimum MCP support, ADR 0029).

Optional redacted payload logging is off unless the user requires it. What it records MUST be erased after `payload_log_retention_days` (default 29, which the user can set up to 90), from log files, the database and backups alike. Payload content MUST be kept apart from the chained log line, which holds only a keyed hash of it, so that erasing it leaves the chain whole. Result content is not recorded.

> Proposed by [ADR 0034](../../docs/adr/0034-ip-pseudonymisation-keeps-the-log-chain-verifiable.md), not yet accepted. It changes the `ip` field and `prev_hash` bullets under Daily log files, the retention bullet under SQLite and the `ip_approvals` row. If it is not accepted, those four revert to ADR 0008 as it stood.

IP addresses are kept apart from the chained log line in the same way. A line carries `ip_ref`, a keyed hash of the address (of the prefix, for an event about an approval), and `prev_hash` covers it. The clear address is stored beside the line in its own `ip` field, outside what `prev_hash` covers, and is erased from the database after 30 days. `ip_ref` stays, so the chain stays verifiable for the whole retention. The key of `ip_ref` MUST come from the OS secret store and MUST differ from the chain key. A signed audit entry for an approval names the prefix by `ip_ref` and its length, so erasing the clear prefix does not break the signature **[ASSUMPTION]**.

#### Daily log files

- One file per day, `mcpbridge-<node_id>-YYYYMMDD-NNN.jsonl`. When a file reaches 5 MB it rolls to the next `NNN` the same day.
- Days roll at 00:00 UTC, rather than local time, so nodes in different zones line up.
- One JSON object per line: `ts`, `level`, `event`, `node_id`, `peer_node_id`, `session_id`, `channel_name`, `ip_ref`, `code`, `detail`, `prev_hash`, and `ip`, the clear address, which `prev_hash` does not cover.
- `prev_hash` is an HMAC-SHA256 of the previous line without its `ip` field, keyed with a secret from the OS secret store, and a signed daily checkpoint is sent to the peer node, so edits cannot be hidden by recomputing the chain.
- Closed files are imported into SQLite, then kept on disk for `log_file_retention_days` (default 14) and deleted.

#### Events logged (all of them)

| Group | Events |
|---|---|
| Connection | listen start/stop, dial, TLS up, binding used (gRPC or WebSocket), heartbeat lost, disconnect |
| Trust | cert trust level, warning shown, warning accepted or rejected, held check refused for a limit, pin stored, pin rotated, revocation check |
| Auth | challenge sent, proof OK, proof failed, bearer credential refused, key rotated |
| Whitelist | request, pending approval, approved, denied, active, expired |
| Session | open, E2E agreed, accepted, rekey, resume OK, resume rejected, close |
| Transport | CRC mismatch, Nack, retransmit, reassembly timeout, rate limited, decompress limit |
| LEM (metadata) | message id, kind (endpoints only), size, chunk count, latency, result code |
| Admin | config change, endpoint registered, operator login, approval decisions |

#### SQLite: config store and long-term logs

One database file per node, opened in WAL mode so the log writer and readers do not block each other.

| Table | Holds |
|---|---|
| `config` | Key/value settings, including transport limits and binding choice |
| `nodes` | Known peers: node id, role, current pin, next pin, trust level |
| `api_keys` | Key ids, public keys, scopes, valid from/until; no secrets |
| `endpoints` | Registered endpoints and `allowed_clients` |
| `ip_approvals` | Node id, address prefix, status, approved by, approved at, expires at. The clear prefix stays while the approval is pending or approved, and is erased 30 days after it is denied, expired or revoked **[ASSUMPTION]** |
| `sessions` | Session id, channel name, peers, opened, closed, close reason |
| `events` | Every log line imported from the daily files, indexed by time, node, session and event |
| `audit_chain` | Last `prev_hash` per day, to verify the chain after import |

- Long-term retention: `log_db_retention_days` (default 365), pruned daily. The clear `ip` of an event is erased after 30 days and `ip_ref` stays, so the chain still verifies. The database has a schema version table with forward-only migrations, a single writer process, and nightly VACUUM INTO backups.
- Verifiers store only public keys. A node's own private keys (Noise static, certificate, API key) live in DPAPI on Windows, the OS keychain, or a key file readable only by the service account elsewhere, never in SQLite.
- C#: `Microsoft.Data.Sqlite`; logs with Serilog `File` sink (`rollingInterval: Day`, `fileSizeLimitBytes: 5242880`, `rollOnFileSizeLimit: true`).
- Node: `better-sqlite3`, or the built-in `node:sqlite` on Node 22.5 and later; logs with `pino` plus `pino-roll` (`frequency: 'daily'`, `size: '5m'`).
- Shared hosts often block native modules, so the Node build falls back to `node:sqlite` or the WebAssembly `sql.js`, and to files only if neither is available.

| Setting | Default |
|---|---|
| log_max_file_bytes | 5 MB |
| log_roll_interval | daily |
| log_file_retention_days | 14 |
| log_db_retention_days | 365 |
| payload_log_retention_days | 29 |
| log_level | info (all protocol events are info or higher) |
| log_payloads | off; redacted, endpoint-only when on |

