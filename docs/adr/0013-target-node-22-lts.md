# ADR 0013: Target Node 22 LTS

Status: Accepted · Date: 2026-11-25 · Source: Repository setup, 2026-11-25 [ASSUMPTION]

## Decision

The protocol doc said Node 20 LTS or later [ASSUMPTION]. The repository targets Node 22 LTS (`engines: ">=22.12"` in `src/node/package.json`, CI `node-version: 22`), matching the .NET 10 floor set in ADR-0011.

## Consequences

- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
- See the protocol text in [docs/protocol](../protocol/mcpbridge-protocol-v0.3.md) for the normative detail.
