# Review: rekey rules and rule precedence

Date: 2026-11-30 · Feature: [004](spec.md) · Trigger: the owner's decision to follow the protocol on rekeying (change guide D-9), with a review for rule precedence conflicts.

Precedence used: constitution, then protocol, then ADRs, then feature specs (`CLAUDE.md`, "Sources of truth"). Each finding is read as a chain: a base rule, a rule in the middle, and a result that cancels the base rule. **Precedence settles a chain only when the clashing rules have different ranks.** When both are in the same document, the rule in the middle needs a bounded wording change.

## Specification facts used

Noise revision 34, section 11.3 (read from the published page):

- When to rekey is the application's choice, and it can signal a rekey by sending a message.
- Rekey works on one cipher state, that is, one direction.
- "rekey only updates the cipherstate's k value, it doesn't reset the cipherstate's n value".

`Rekey()` also leaves the handshake hash unchanged: section 4.2 defines `REKEY` as a function of the key alone.

## Settled by "follow the protocol"

| Id | Chain | Rank | Resolution |
|---|---|---|---|
| RK-4 | The protocol requires Noise `Rekey()`. ADR 0015 says the project rekeys by renegotiating the session instead. The required call is then treated as unused. | Protocol over ADR | The ADR statement never had effect. [ADR 0021](../../docs/adr/0021-rekey-with-noise-rekey.md) corrects it. |
| RK-5 | ADR 0015 and spec 001 (A02) say that rekeying keeps the nonce far from its limit. `Rekey()` does not reset the nonce, so it does no such thing. | A wrong fact, not a rank question | Corrected in ADR 0021 and spec 001. The practical conclusion stands for another reason: 2^64 messages are out of reach, and the library stops at the limit. |

## Not settled by it: the protocol conflicts with itself

| Id | Chain | Rules | Options |
|---|---|---|---|
| RK-1 | The channel name comes from the handshake hash and is **new for every rekey**. Rekeying uses Noise `Rekey()`. `Rekey()` leaves the hash unchanged, so **the name cannot be new**. | Protocol Glossary and FR-004-04 against protocol Sealed traffic and FR-004-07 | (a) The name changes only with a new handshake. (b) Define a name for each rekey from the hash and a rekey count. |
| RK-2 | Thresholds are **per direction**. One `Rekey` message makes **"both sides call Noise Rekey()"**, without saying for which direction. If both directions change, messages already travelling the other way were sealed with the old key, fail to decrypt, and close the session, **against "rekey under load causes no message loss"**. | Protocol Sealed traffic and the `.proto` comment, against FR-004-05 and SC-004-03 | A `Rekey` message changes only its sender's sending direction: the sender rekeys its sending state right after sending it, and the receiver rekeys its receiving state right after opening it. Order on the stream keeps both in step. The library supports each direction separately. |
| RK-3 | Both sides MUST rekey **every 2^20 messages**. `rekey_after_messages` can be **set up to 2^32**, and the lower value of the two sides applies. A permitted setting then breaks the MUST. | Protocol Sealed traffic and FR-004-07 against the protocol limits table | (a) Make 2^20 the highest permitted value, with lower values allowed. (b) Reword the MUST to follow the agreed limit. |

The conflict in RK-1 probably explains the statement in RK-4: a renegotiated session gets a new hash and so a new name, but never calls `Rekey()`. **[ASSUMPTION]** No document says so.

## A constitution requirement not met today

| Id | Finding |
|---|---|
| RK-6 | Constitution XIII requires a security fix in copied code to have "a regression test proving the result, not a code read alone". The `Rekey()` fix does not: its test also passes with the wrong key bytes, and its own comment and ADR 0015 say the correct bytes rest on reading the specification. The register also rates the original bug lower because nothing calls `Rekey()`. Following the protocol makes that path required. **Needed before rekeying is built:** a known-answer test of the new key (task T001-031), and the same check for the Node library. |

## Related gaps, not conflicts

- The rekey rule sits under end-to-end sealed traffic. Hop connections also use Noise transport keys and can stay open a long time, and no rule says whether they rekey.
- `BridgedSession` adds both directions together, against the protocol and the data model (SEC-05).
- `TransportLimits` accepts the full 2^32 range (RK-3).
- If resume moves to new keys ([resume review](resume-security-review.md)), each resume starts a new count, and a lost `Rekey` message cannot leave the sides out of step.
- No constitution principle names rekeying.

## Effect on work

Rekeying (T004-009) should not be built until RK-1, RK-2 and RK-3 are answered and T001-031 passes. Each answer changes the protocol, so it needs an ADR and a spec update in the same change.
