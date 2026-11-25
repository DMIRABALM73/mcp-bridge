# ADR 0005: Operator approval of first-seen IP prefixes

Status: Accepted · Date: 2026-11-25 · Source: David, 2026-11-25

## Decision

IPv4 /32, IPv6 /64 by default; wider per-node prefixes allowed for CGNAT. Pending limits 4 per prefix, 256 total, 60 s wait. In mode A the relay host owner approves and the local side is untrusted until approved.

## Consequences

- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
- See the protocol text in [docs/protocol](../protocol/mcpbridge-protocol-v0.3.md) for the normative detail.
