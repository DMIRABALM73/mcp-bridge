# ADR 0002: Noise XX for hop and end-to-end identity

Status: Superseded by [ADR 0030](0030-node-identity-after-the-noise-handshake.md) · Date: 2026-11-25 · Source: Three-role review, applied in v0.3

> The superseding record keeps Noise XX and moves identity out of messages 2 and 3, which could not be built as described.

## Decision

Every hop and every bridged session starts with `Noise_XX_25519_ChaChaPoly_SHA256`. Messages 2 and 3 carry an `IdentityPayload` (cert chain, API key id, signatures over the handshake hash with labels `mcpbridge/v1/hop` / `mcpbridge/v1/e2e`). TLS is plumbing only. Replaces the v0.2 mTLS + TLS-exporter binding, which broke behind TLS-terminating proxies and in .NET.

## Consequences

- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
- See the protocol text in [docs/protocol](../protocol/mcpbridge-protocol-v0.3.md) for the normative detail.
