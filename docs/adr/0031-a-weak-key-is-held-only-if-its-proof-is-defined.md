# ADR 0031: A weak key is held only if its proof of possession is defined

Status: Accepted · Date: 2026-12-01 · Source: David, 2026-12-01 · Supersedes in part [ADR 0023](0023-weak-keys-are-held-and-shown-as-a-risk.md) and [ADR 0025](0025-p384-and-p521-meet-the-minimum-key-policy.md)

> [ADR 0032](0032-rsa-keys-have-size-and-exponent-limits.md) (accepted 2026-12-01) narrows the weak RSA keys that can be held to 2 048 to 3 071 bits.

## Context

A check is held only after the peer has proven that it holds the certificate key (FR-001-21). ADR 0023 holds every weak key, and ADR 0025 leaves other key types to be warned about. No signature scheme exists for many of those keys, so they cannot give that proof. The compliance register also said that ECDSA must use P-256 or stronger ([analysis](../security/identity-signature-analysis.md), F-6).

## Owner's ruling (2026-12-01)

Keep holding weak keys where their proof is defined, and reject any key without one. The choice named three consequences: a new record, a limited exception in the compliance register, and a list of weak curves that is still to be chosen. Rejecting every weak key was offered and not chosen.

## Acceptance

On 2026-12-01 the owner accepted this record, with what it says a rejection logs, which was proposed as an assumption. The list of weak curves stays open and empty. Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.

## Decision

- A certificate key with no defined signature scheme is rated REJECT and closed with `CERT_INVALID`. It is never held.
- The keys that meet the minimum policy have the schemes of [ADR 0030](0030-node-identity-after-the-noise-handshake.md).
- **Weak keys that can be held:**

| Weak key | Scheme for the proof |
|---|---|
| RSA below 3072 bits | The RSA scheme of ADR 0030. A key too short to make such a signature cannot prove possession and is rejected |
| Elliptic curves below P-256 | **None listed yet.** Until the owner chooses a list, each is rejected |

- A key of a type that the policy does not list, such as one on secp256k1, is rejected. It is not held. The rejection is logged with the key's algorithm and size or curve, and does not call the key weak.
- Everything else in ADR 0023 stays for a weak key that can be held: it is held even when pinned, the warning leads with the weakness, acceptance covers one held check and needs the fingerprint.

## Exception in the compliance register

The rule that signatures use P-256 or stronger, and RSA of 3072 bits or more, has one exception: **verifying** the proof of a weak key listed above, so that the check can be held. If the operator accepts it, that one connection rests on that proof. Today the list holds RSA only.

## Consequences

- Compared with today's requirements, fewer certificates are held: weak curves and unlisted key types are now rejected.
- The warning contract loses its `type-not-allowed` entry. Its `curve-too-weak` entry applies only to curves that are later listed.
- The policy code changes with T001-053.
- Adding a weak curve needs its scheme, accept and reject vectors in both stacks, a register entry and an update of this record or a later one.

## Open questions

- Which elliptic curves below P-256, if any, may be held?
