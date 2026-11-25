# ADR 0003: Asymmetric API keys, no bearer keys

Status: Accepted · Date: 2026-11-25 · Source: David, 2026-11-25

## Decision

API keys are Ed25519 key pairs with scopes and validity, proven by signing the handshake hash. Verifiers store public keys only. Bearer and shared-secret keys are not implemented (prevents connection mending and hijack).

## Consequences

- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
- See the protocol text in [docs/protocol](../protocol/mcpbridge-protocol-v0.3.md) for the normative detail.
