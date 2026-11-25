# ADR 0008: Logging: all events, daily 5 MB files, SQLite long term

Status: Accepted · Date: 2026-11-25 · Source: David, 2026-11-25

## Decision

Daily JSONL files capped at 5 MB with an HMAC chain; SQLite (WAL) for config and long-term events; 14 days of files, 365 days in the DB, IP pseudonymisation after 30 days.

## Consequences

- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
- See the protocol text in [docs/protocol](../protocol/mcpbridge-protocol-v0.3.md) for the normative detail.
