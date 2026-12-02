# ADR 0025: ECDSA P-384 and P-521 meet the minimum key policy

Status: Accepted · Date: 2026-11-30 · Source: David, 2026-11-30

> [ADR 0031](0031-a-weak-key-is-held-only-if-its-proof-is-defined.md) (accepted 2026-12-01) changes part of this record: a key type that the policy does not list is rejected instead of warned about. [ADR 0030](0030-node-identity-after-the-noise-handshake.md) fixes the signature schemes.

> [ADR 0032](0032-rsa-keys-have-size-and-exponent-limits.md) (accepted 2026-12-01) limits RSA keys in the policy to 8 192 bits, with an allowed public exponent.

## Context

The protocol's minimum key policy named Ed25519, ECDSA P-256 and RSA 3072, and spec 001 holds keys weaker than that. P-384 and P-521 are stronger than P-256, but the code knows only P-256 and would treat them as weak.

## Decision

The policy allows Ed25519, ECDSA on P-256, P-384 or P-521, and RSA 3072 or more. An elliptic curve smaller than P-256 is weak. Any other key type is not allowed, and its warning does not call it weak. The protocol and spec 001 (FR-001-05) say so. Every other certificate check still applies.

## Consequences

- Certificate facts must name the curve, so that warnings are accurate (T001-038). Allowing only the three listed types was offered and not chosen.
- Both stacks must verify identity signatures made with these curves. The signature hash and encoding for ECDSA, including P-256, are not specified yet; spec 001 holds the question, and it is needed before T001-008.
- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
