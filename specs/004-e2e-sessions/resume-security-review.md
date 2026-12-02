# Review: resuming a session with new keys

Date: 2026-11-30 · Feature: [004](spec.md) · Status: **Exploration. Nothing here is adopted.** The protocol and the requirements are unchanged.

The owner asked to explore resuming with new keys first, with a design and security review and a look at the attack surface (2026-11-30). This is that review. It comes from reading the rules and code and from one library test. **It is not an external cryptographic review**, which the protocol requires before 1.0. The candidate design is untested. Severity is this review's judgement.

## Why the current design needs to change

| Id | Conflict | Rules |
|---|---|---|
| RS-1 | A resumed session opens a **new session call**. One rule says every session call runs a new Noise XX handshake. Another says the first message on that new call is a `Resume` sealed under the **old** keys. | Protocol, End-to-end encryption, and FR-004-01 against protocol, Resume without connection mending, and FR-004-08 |
| RS-2 | Each side counts nonces itself, and they are not sent. After messages are lost, the sealed `Resume` cannot be decrypted. A skipped counter must close the session. | FR-004-05 against FR-004-08 |

RS-2 was tested with the copied library: after two lost messages, the sealed `Resume` failed to decrypt. It opened only after the two lost messages were delivered first. Both conflicts are between rules of equal rank, so precedence cannot settle them. New keys remove both.

## Candidate design **[ASSUMPTION]**

1. The endpoint opens a new session call with the same `session_alias`. The EC side stays the Noise initiator, whichever side reconnected.
2. Both run the same `Noise_XX_25519_ChaChaPoly_SHA256` handshake with identity payloads, and the **full** trust checks again. A pre-shared key pattern is not used, because it would change the suite name that FR-004-01 fixes.
3. Continuity proof. While the first session is live, the connector side sends a random 32-byte resumption secret inside the sealed channel. After the new handshake, each side sends a sealed `Resume` with its last received `seq` and `HMAC-SHA256(secret, label ‖ role ‖ new handshake hash)`.
4. A resume is accepted only if the peer is the same node, with the same pinned certificate key or a validly announced rotation.
5. A new secret is issued after each resume. The old one is erased when used, or when the resume window ends.
6. Sequence numbers continue across key changes. Unacknowledged messages are sealed again under the new keys.
7. The suspended session changes only after the handshake, trust checks and proof have **all** passed.

**The old handshake hash cannot be the proof.** Noise computes it from the bytes sent in the handshake (rev 34, section 5.2: each ciphertext is mixed into the hash). The bridge relays those bytes, so it can compute the hash, and the channel name comes from it. The copied library exposes no other secret derived from the old session, so the secret has to be sent inside the sealed channel.

## Attack surface

"Control" states what a requirement would have to say. Each needs a test of both the refused and the accepted case.

| Id | Threat | Severity | Control |
|---|---|---|---|
| RA-1 | **Takeover.** Another node with a valid identity and allowed access learns the alias and resumes someone else's session, receiving retransmitted data. | High | Same node identity as the first session **and** the continuity proof. Neither alone is enough. |
| RA-2 | A design that proves ownership with a public value, such as the old handshake hash or the alias. | High | The proof uses a secret that only ever travelled inside the sealed channel. |
| RA-3 | **Replay, reflection or relay** of a proof by the bridge or a peer. | High | The proof binds the new handshake hash and the sender's role under a resume-only label. |
| RA-4 | **Stolen secret** from memory. | Medium | The thief also needs the node's identity keys. Keep it in memory only, never log or store it, use it once and erase it. Today, stolen session keys alone allow a takeover. |
| RA-5 | **An unauthenticated or repeated attempt destroys the session.** Today `BridgedSession.Resume` closes the session if it is not suspended or the claimed `seq` is impossible. | High | Call it only after authentication. A failed or duplicate attempt leaves the session as it was. |
| RA-6 | **Exhaustion.** Each attempt costs a hop handshake, an end-to-end handshake, signature checks and a revocation check. | Medium | Rate limit per node and allow one attempt in flight per session. The protocol says the bridge pairs calls by alias; require it to pair only the two nodes the alias was issued to. **After a restart a stateless bridge no longer knows them**, so the endpoints must enforce this too. |
| RA-7 | **Alias squatting.** A node that knows the alias pairs first and blocks the real peer. | Low to Medium | A failed pairing frees the alias at once. Log it as a security event. |
| RA-8 | **A request runs twice** after retransmission, repeating a tool call or a model job. | High | Discard repeats by authenticated `seq` and `message_id` across key changes. If that state is lost, reject the resume. |
| RA-9 | A **false last received `seq`**, to force data to be sent again or skipped. | Medium | Accept only a value between the last acknowledged and the last sent. Close on anything else, after authentication. |
| RA-10 | **Plaintext retained for retransmission.** Sealing again under new keys needs the plaintext, which holds prompts and answers, for up to the resume window (300 s, at most 3 600 s). | Medium | Memory only, a byte limit, removal on `Ack`, erasure at expiry or close. Never logged or written to disk (Constitution VIII). |
| RA-11 | **Downgrade** on resume: weaker features, larger limits or more allowed reverse methods. | Medium | Features must equal the first session's or be stricter. |
| RA-12 | **Stale authorization.** Today a resume checks no certificate, revocation, API key or `allowed_clients` again. | High | Run every check of a new session. Revocation also ends suspended sessions. Depends on fixing SEC-01 to SEC-03. |
| RA-13 | Both sides resume at once, or two attempts race. | Medium | One initiator, one attempt in flight, and a single atomic switch to the new keys. |
| RA-14 | A failed handshake object is used again. | Medium | Discard it after any error (SEC-06, VSEC-05). |
| RA-15 | **Window runs out** while a new address waits for operator approval. | Low (availability) | State that the session then ends with `RESUME_REJECTED`. |

## Compared with the current design

| | Current: old keys | Candidate: new keys |
|---|---|---|
| Lost messages | Resume fails (RS-2) | No counter to realign; `SetNonce` stays unused |
| Every session call runs XX | Contradicted (RS-1) | Holds |
| Old keys stolen | Enough to take over | Not enough |
| Trust checked again | No | Yes |
| Later traffic after a key theft | Exposed while the same keys are used | New ephemeral keys protect it |
| New risks | | The continuity binding is new security logic (RA-1 to RA-3), each resume costs a full handshake, and one more secret exists |
| Channel name | Unchanged | Changes with the new handshake |

**Assessment:** the candidate is the better direction, provided RA-1, RA-2, RA-3, RA-5, RA-8 and RA-12 become requirements with tests. Its main new risk is getting the continuity proof wrong. It should go to the external review.

## What adopting it would change

Under the spec rules, the protocol, an ADR and this spec change together, and a wire change also needs test vectors and code for both stacks (`proto/CLAUDE.md`).

- Protocol: Resume without connection mending, Reconnect when an IP changes, the `PEER_OFFLINE` and `RESUME_REJECTED` actions, the `resume_window_seconds` limit text and the "Session hijack" row. `docs/security/threat-model.md` repeats that row.
- Wire: fields for the resumption secret and the proof.
- This spec: FR-004-08, user story 3, the edge cases and the data model (`KeysHeldUntil`).
- Code: `BridgedSession`, the error action table and task T004-010.

## Not covered

Traffic analysis, a compromised endpoint host, the hop connection's own reconnect, and the WebSocket binding.
