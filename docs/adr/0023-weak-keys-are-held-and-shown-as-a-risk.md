# ADR 0023: A certificate with a weak key is held, even when saved, and shown as a risk

Status: Accepted · Date: 2026-11-30 · Source: David, 2026-11-30 (completed the same day, before first commit, with the length of an acceptance, the alert wording, separate session approval and the fingerprint in every profile)

> [ADR 0031](0031-a-weak-key-is-held-only-if-its-proof-is-defined.md) (accepted 2026-12-01) narrows this record: a weak key is held only if its proof of possession is defined.

> [ADR 0032](0032-rsa-keys-have-size-and-exponent-limits.md) (accepted 2026-12-01) rejects RSA keys below 2 048 bits.

## Context

The protocol's trust table said both that a certificate matching a stored pin is accepted and that a key below policy is WARN, without saying which wins. The owner decided to hold it, to warn about the weak certificate as an obvious risk, and not to encourage users into bad practice.

## Decision

- A key below the minimum policy rates WARN, even when the certificate matches a stored pin or the announced next pin. A pin does not make a key stronger.
- Wherever the warning is shown, it leads with the main reason, naming the type of weakness. It says plainly that this is a security risk, names the algorithm, size or curve and minimum policy, and recommends replacing the certificate. The wording is [the warning contract](../../specs/001-trust-handshake/contracts/weak-key-warning.md).
- Accepting covers only the connection that is on hold. The next trust check holds the certificate again, and a decision given after that connection has closed accepts nothing. A lasting or time-limited exception was offered and not chosen.
- Each trust check is approved on its own. An accepted node connection does not cover its sessions. One approval covering the sessions of an open connection was recommended and not chosen: the owner requires session control. Each held check says what it applies to.
- Accepting a key below policy needs the fingerprint in every profile, Development included. The Admin service enforces it, so it holds for every surface. Keeping one click in Development was offered and not chosen.
- Acceptance is never the default, preselected or recommended choice. The production profile's typed fingerprint still applies.

The protocol's trust rules and spec 001 (FR-001-17, FR-001-18) say so. This settles the weak key question that [ADR 0022](0022-expiry-warnings-follow-certificate-lifetime.md) left open.

## Consequences

- Rotation to a weak next pin is no longer accepted silently (change guide SEC-03). The code does this once T001-033 is done; today it holds a weak key only on the current pin.
- A pending warning must carry the key's algorithm and size. The wire message does not today (T001-034).
- Accepting still stores a pin, which detects a changed key but does not clear a weak one.
- Repeated holds are intended: they push toward replacing the certificate. An unattended node with a weak key does not reconnect until someone decides in time.
- For one session, a node with a weak key is checked at its session call by the bridge and end to end by the other endpoint, and each decides for itself. A bridge with a weak key is held by each endpoint on each of its session calls. Each hold waits at most 60 s.
- A node with a weak key can raise many alerts by opening sessions. Whether the limits on waiting approvals apply is open in spec 001.
- Testing with weak keys in Development takes more steps. Other warnings keep the one-click acceptance there.
- The comment on `typed_fingerprint` in the `.proto` file still says it is for the production profile; it changes with the code (T001-037).
- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
