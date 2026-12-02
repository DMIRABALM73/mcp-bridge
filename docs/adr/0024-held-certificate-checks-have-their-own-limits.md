# ADR 0024: Held certificate checks have their own limits, set by the verifier alone

Status: Accepted · Date: 2026-11-30 · Source: David, 2026-11-30

## Context

Each trust check is approved on its own ([ADR 0023](0023-weak-keys-are-held-and-shown-as-a-risk.md)), so one node can raise a held check for every session it opens and flood the operator with alerts. The owner chose separate configurable limits for certificate checks. Reusing the limits on connections waiting for approval was recommended and not chosen.

## Decision

- A verifier limits the certificate checks it holds at one time: for each peer certificate key (`max_trust_holds_per_peer`, default 4) and in total (`max_trust_holds_total`, default 32), each from 1 to 1 024. **[ASSUMPTION]** on these numbers: the owner did not give them.
- The limits are the verifier's own settings. They are not transport limits: they are not advertised in `Hello`, no peer can change them, and the "smaller of the two" rule does not apply. Otherwise the side being checked could lower the checker's limit.
- A check is held and counted only after the peer has proven it holds the certificate key, so nobody can use up another certificate's places.
- A check over a limit is closed without being accepted, as pending trust, and logged. It raises no alert of its own.

The protocol's trust rules and events, spec 001 (FR-001-21, FR-001-22) and spec 007 say so.

## Consequences

- The limits cover every held certificate check, whatever its reason.
- A node with a weak key and more than four checks waiting has the rest refused until places free up.
- The first limit counts by certificate key, because the end-to-end verifier does not see the peer's address. A holder of many keys can still fill the total and keep other checks out for up to 60 s at a time.
- Where the settings are named in each stack's configuration is left to the plan. The code does not have them yet (T001-036).
- The existing limits on connections waiting for approval are still listed as negotiated transport limits; spec 002 holds the question.
- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
