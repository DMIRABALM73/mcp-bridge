# ADR 0022: Expiry warnings follow the certificate's lifetime; a fixed period is the operator's choice

Status: Accepted · Date: 2026-11-30 · Source: David, 2026-11-30

## Context

The protocol held any certificate that expired within 14 days. It also recommends certificates of 7 days or less, so every recommended certificate was held, even when it matched a stored pin, while its table also said a pin match is accepted. The owner asked for earlier action and to try 3 or 7 days. A fixed 7 days would warn on every certificate of 7 days or less as soon as it is issued.

## Decision

- By default, a certificate is nearing expiry when the time left is less than the smaller of 7 days and half of its lifetime. **[ASSUMPTION]** on the two numbers: the owner did not restate them when settling the rule.
- An operator MAY set a fixed warning period instead. It is NOT RECOMMENDED and applies only when the operator sets it.
- A certificate that matches a stored pin is not held for nearing expiry. The REJECT conditions still apply.

The protocol's trust table and spec 001 (FR-001-15, FR-001-16) say so.

| Certificate lifetime | Default: warning starts with less than this left |
|---|---|
| 3 days | 1.5 days |
| 7 days | 3.5 days |
| 14 days or more | 7 days |

## Consequences

- A newly issued certificate is never held for nearing expiry under the default.
- A certificate lasting more than 14 days gets 7 days of notice, where it had 14. One lasting 7 to 14 days is no longer held for most of its life.
- A warning does not limit how long a stolen key works. The certificate's lifetime and revocation do. This record adds no lifetime limit; the existing 7-day requirement for nodes on shared hosts is not yet enforced, and revocation checking is not yet built (T001-016).
- Not settled here: whether a pinned certificate with a weak key is held (settled later by [ADR 0023](0023-weak-keys-are-held-and-shown-as-a-risk.md)), and whether a pinned certificate nearing expiry is still reported (spec 001).
- The code still uses 14 days until task T001-032 is done.
- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
