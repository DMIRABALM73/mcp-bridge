# ADR 0004: CA-agnostic certificates with trust warnings

Status: Accepted · Date: 2026-11-25 · Source: David, 2026-11-25

## Decision

Private, open-source/ACME and commercial CAs are allowed. Trust levels PINNED, CA_TRUSTED, PRIVATE_CA, WARN, REJECT. WARN holds the connection for an operator; the production profile needs a typed fingerprint.

## Consequences

- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
- See the protocol text in [docs/protocol](../protocol/mcpbridge-protocol-v0.3.md) for the normative detail.
