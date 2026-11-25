# ADR 0001: Bridge is a role, deployable in three modes

Status: Accepted · Date: 2026-11-25 · Source: David, 2026-11-25

## Decision

EMCPB can run on a third host (A), the external side (B) or the local side (C), like an OpenVPN server. The protocol, trust checks and E2E encryption are identical in all modes; co-located hops keep every check.

## Consequences

- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
- See the protocol text in [docs/protocol](../protocol/mcpbridge-protocol-v0.3.md) for the normative detail.
