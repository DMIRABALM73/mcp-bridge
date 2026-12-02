# ADR 0021: Rekey with Noise `Rekey()`, as the protocol says

Status: Accepted · Date: 2026-11-30 · Source: David, 2026-11-30 · Corrects two statements in [ADR 0015](0015-vendor-and-retarget-noise-net-to-net10.md); the rest of ADR 0015 stands

## Context

The protocol requires both sides to call Noise `Rekey()`. ADR 0015 said the project rekeys by session renegotiation instead, and that rekeying keeps the nonce far below its limit. The protocol outranks an ADR. `Rekey()` also does not reset the nonce (Noise revision 34, section 11.3). See the [rekey review](../../specs/004-e2e-sessions/rekey-precedence-review.md).

## Decision

Rekeying uses Noise `Rekey()`, as the protocol and FR-004-07 say.

These statements in ADR 0015 are withdrawn:

1. "we rekey by session renegotiation per `rekey_after_messages`, not this ratchet". It follows that the `Rekey()` path is required, not unused.
2. That `rekey_after_messages` keeps the nonce far below 2^64. What protects the nonce limit is that the library stops at it. The limit is out of reach in practice, and a new handshake starts a new count.

## Consequences

- The earlier `Rekey()` bug fix now sits on a required path. A known-answer test is needed before rekeying is built (task T001-031).
- The decision does not settle three places where the protocol conflicts with itself: the channel name on rekey, which direction a `Rekey` message changes, and a configurable threshold above the required one (RK-1 to RK-3). Each needs its own protocol change and ADR.
- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
