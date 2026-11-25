# ADR 0009: Management surfaces: TypeScript commands on the site, minimal local UI at home

Status: Accepted · Date: 2026-11-25 · Source: David, 2026-11-25

## Decision

The external side gets a `BridgeAdmin` TypeScript command API (approvals, trust, keys, nodes, sessions, fallback, audit) gated by operator login, MFA and roles. The local side serves a minimal web UI on 127.0.0.1:8765 plus a matching CLI. Both are clients of the one Admin service.

## Consequences

- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
- See the protocol text in [docs/protocol](../protocol/mcpbridge-protocol-v0.3.md) for the normative detail.
