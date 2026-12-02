# Feature spec: End-to-end sessions: sealing, rekey and resume

Feature: `004-e2e-sessions` · Status: Draft · Milestone: M1 · Owner: David · Created: 2026-11-25
Bounded contexts: Channel, Messaging · Protocol: [mcpbridge-protocol-v0.3](../../docs/protocol/mcpbridge-protocol-v0.3.md)

## Summary

On every session call, EMCPC and LMCPC run their own Noise XX handshake through the bridge and then exchange only sealed LEMs. The bridge sees ciphertext and an opaque alias. After an IP change, a sealed `Resume` under the existing session keys continues the session without the bridge holding state.

## Clarifications

### Session 2026-11-26

- Q: Which Base32 variant for the channel name? → A: Standard RFC 4648 Base32, upper-case, no padding — confirmed as the right default rather than a non-standard variant (z-base-32, Crockford, etc.). `docs/protocol/mcpbridge-protocol-v0.3.md` and `proto/mcpbridge/v1/mcpbridge.proto` are now explicit about this instead of just saying "8 base32 characters."

### Session 2026-11-30

- Q: Rekey with Noise `Rekey()`, as FR-004-07 says, or by renegotiating the session, as ADR 0015 said? (change guide D-9) → A: Follow the protocol, correct ADR 0015, and review for rule precedence conflicts. Done: [ADR 0021](../../docs/adr/0021-rekey-with-noise-rekey.md) and the [rekey review](rekey-precedence-review.md). FR-004-07 is unchanged.
- Q: Resume as written cannot decrypt after messages are lost. Which direction should be explored? → A: Explore new keys first, with a design and security review and an attack surface review. Done: [resume review](resume-security-review.md). **Nothing is adopted:** FR-004-08 and user story 3 are unchanged, and resume must not be built as written (T004-010).

### Session 2026-12-01

- Q: How is identity proven end to end? → A: As on a hop, after the handshake ([ADR 0030](../../docs/adr/0030-node-identity-after-the-noise-handshake.md); spec 001, Session 2026-12-01). FR-004-01, FR-004-03 and user story 1 change; sealing, rekeying and resume do not.

## User stories

### US1 - End-to-end handshake and acceptance (P1)

The EMCPC and LMCPC verify each other directly; the bridge only forwards bytes.

**Independent test:** Run a session through a bridge that logs everything it sees; check it contains no identities, methods or payloads.

**Acceptance scenarios**

1. Given a paired session call, when EMCPC sends message 1, then the bridge forwards it unchanged to LMCPC.
2. Given the completed handshake and LMCPC's identity message, when EMCPC verifies it against its own trust policy, then it sends its own identity message with the chosen features.
3. Given a valid identity message from EMCPC, when LMCPC checks certificate, API key scope and `allowed_clients`, then it sends `SessionAccepted` with the channel name.

### US2 - Sealed traffic with counters and rekey (P1)

Each chunk is one Noise transport message; nonce gaps or repeats close the session; keys rotate on schedule.

**Independent test:** Replay one sealed chunk and check the session closes with `E2E_FAILED`.

**Acceptance scenarios**

1. Given a repeated or skipped nonce, when received, then the session closes with `E2E_FAILED`.
2. Given 2^20 messages or 1 GiB in a direction, when the threshold is reached, then a sealed `Rekey` is sent and both sides call Noise `Rekey()`.

### US3 - Resume after an IP change (P1)

The home router reboots and the connector comes back from a new address within 5 minutes; the session continues.

**Independent test:** Drop the LMCPC connection, reconnect from a new approved address within the window, and check no MCP request is lost.

**Acceptance scenarios**

1. Given session keys kept for `resume_window_seconds`, when the endpoint opens a new session call with the same alias and a sealed `Resume(last_received_seq)`, then the peer answers `Resume` and both retransmit from the other's last seq.
2. Given a stolen alias without the keys, when a third party sends `Resume`, then it fails to decrypt and the session is unaffected.
3. Given the window expired, then the session closes with `RESUME_REJECTED`, requests in progress fail, and the client sends them again as new requests.

## Edge cases

- The bridge moves a chunk between messages: sealed header check fails, `E2E_FAILED`.
- Both sides resume at once: each answers the other's `Resume`; retransmit is idempotent by seq.
- LMCPC restarted and lost keys: `RESUME_REJECTED`.
- Feature lists disagree: the initiator's chosen set must be a subset of the responder's offer, or `UNSUPPORTED_VERSION`.

## Functional requirements

| Id | Requirement |
|---|---|
| FR-004-01 | EMCPC and LMCPC MUST run `Noise_XX_25519_ChaChaPoly_SHA256` end to end on every session call, then exchange identity messages as spec 001 says (FR-001-02, FR-001-28), with the `e2e` labels of FR-001-23. |
| FR-004-02 | Each endpoint MUST verify the other's identity with its own trust policy; the bridge's rating MUST NOT be relied on. |
| FR-004-03 | LMCPC MUST check the EMCPC's API key scope and the endpoint's `allowed_clients` before sending `SessionAccepted`, which MUST follow both identities and precede any LEM. |
| FR-004-04 | The channel name MUST be `EMCH-` plus the first 8 RFC 4648 Base32 characters (upper-case, unpadded) of the handshake hash, new per session and per rekey. |
| FR-004-05 | Each LEM chunk MUST be one Noise transport message; a nonce counter gap or repeat MUST close the session with `E2E_FAILED`. |
| FR-004-06 | `session_alias`, `message_id`, chunk index and count MUST be repeated in the sealed header and checked after decryption. |
| FR-004-07 | Both sides MUST rekey every 2^20 messages or 1 GiB per direction, signalled inside the sealed stream. |
| FR-004-08 | Endpoints MUST keep session keys for `resume_window_seconds` after `PEER_OFFLINE` and MUST resume only through a sealed `Resume` carrying the last received seq. |
| FR-004-09 | The bridge MUST NOT be able to read, change, reorder or replay anything inside a session. |
| FR-004-10 | The Noise implementation MUST meet the library rule in FR-001-01 and pass the cacophony vectors plus our identity vectors (spec 001, T001-005) in both stacks. |

## Key entities

- **BridgedSession:** session alias, endpoint alias, peer identities (endpoint side only), state, channel name, send/receive seq, bytes and messages since rekey, keys held until.
- **SessionAlias:** opaque id issued by the bridge.
- **ChannelName:** `EMCH-` + 8 RFC 4648 Base32 characters (upper-case, unpadded).

## Success criteria

| Id | Measure |
|---|---|
| SC-004-01 | A bridge-side capture of a full session contains no plaintext identity, method, tool name or payload byte (automated test). |
| SC-004-02 | Resume after a 60 s outage loses zero MCP messages in 100 runs. |
| SC-004-03 | Rekey under load causes no message loss. |

## Open questions

- [NEEDS CLARIFICATION] Resume: RS-1 and RS-2 in the [resume review](resume-security-review.md). FR-004-08 conflicts with FR-004-01, and with FR-004-05 after lost messages. Adopt new keys, and with which continuity proof?
- [NEEDS CLARIFICATION] RK-1: FR-004-04 requires a new channel name for each rekey, but Noise `Rekey()` leaves the handshake hash unchanged.
- [NEEDS CLARIFICATION] RK-2: which direction a sealed `Rekey` message changes.
- [NEEDS CLARIFICATION] RK-3: `rekey_after_messages` allows up to 2^32, while FR-004-07 requires a rekey every 2^20 messages.

## Normative source (protocol v0.3, verbatim)

> Copied from `docs/protocol/mcpbridge-protocol-v0.3.md`. If they differ, the protocol doc wins and this copy must be refreshed.

### End-to-end encryption (non-intercept)

On every session call, EMCPC and LMCPC run their own Noise XX handshake through the bridge and then exchange only Noise-sealed LEMs. The bridge sees ciphertext and an opaque alias; it cannot read, change, reorder or replay anything inside.

#### Session handshake

1. EMCPC sends Noise message 1 on its session call; the bridge forwards it to the paired LMCPC call.
2. LMCPC and EMCPC complete the handshake with messages 2 and 3, which have empty payloads.
3. LMCPC sends its sealed identity message, with the `e2e` labels and its offered features: compression, max sizes, allowed kinds of input request.
4. EMCPC checks LMCPC's identity against its own trust policy (the bridge's word is never enough), and only then sends its own sealed identity message with the chosen features.
5. LMCPC checks EMCPC's identity, API key scope and the endpoint's `allowed_clients`, then sends `SessionAccepted`.

The per-session channel name is `EMCH-` plus 8 RFC 4648 Base32 characters (upper-case, unpadded) of the handshake hash.

#### Sealed traffic

- Each LEM chunk is one Noise transport message (ChaCha20-Poly1305, 64-bit nonce counter per direction). A counter gap or repeat MUST close the session with `E2E_FAILED`.
- The visible envelope carries only `session_alias`, `message_id`, chunk index and count; these are also included in the sealed header and checked after decryption, so the bridge cannot move chunks between messages.
- Both sides MUST call Noise `Rekey()` every 2^20 messages or 1 GiB per direction, signalled inside the sealed stream.

#### Libraries

Noise primitives (X25519, ChaCha20-Poly1305, SHA-256, HKDF) MUST come from maintained libraries, never hand-written; the handshake state machine that orchestrates them MAY be the project's own only while no suitable maintained library exists for that stack, and MUST be replaced once one does (suitable: runs the exact suite, exposes the handshake payloads and handshake hash, has a permissive license and passes the vectors below). In all cases, both stacks pass the shared Noise test vectors (the cacophony vectors plus our own identity vectors: the signed input bytes, and accept and reject signatures for each scheme, each stack verifying what the other signs) before interop testing. C#: `Noise.NET`, vendored at `src/dotnet/vendor/Noise/` and retargeted to `net10.0` (ADR 0015), over `libsodium`. Node: `@mcpbridge/vendor-noise`, an `XX`-only state machine at `src/node/vendor/noise/` over `@noble/curves`, `@noble/ciphers` and `@noble/hashes` (ADR 0016). The Node library MUST be proven against the C# library on the shared vectors before any interop claim. An external cryptographic review is REQUIRED before 1.0.

#### What the bridge can and cannot see

| Bridge sees | Bridge cannot see or change |
|---|---|
| Hop identity of nodes connected to it, session alias, endpoint alias | End-to-end identities, MCP method, tool names, arguments, results |
| Chunk count, padded sizes, timing | Payload CRC, request CRC, seq/ack |
| Whether a session is open | Model prompts and output, LEM kind |

#### Resume without connection mending

After an IP change the endpoint reconnects, repeats the hop handshake and whitelist, and opens a new session call with the same `session_alias`. Its first message is a sealed `Resume` under the existing session keys, carrying its last received `seq`. Only a holder of those keys can produce it, so a stolen alias is useless, and the bridge needs no state. The peer answers with its own `Resume` and both sides retransmit from the other's last `seq`. If either side no longer has the keys, the session is closed and MCP reconnects.


#### Reconnect when an IP changes

1. The endpoint's connection drops or misses three heartbeats; the bridge closes the paired session call with `PEER_OFFLINE`, and both endpoints keep their session keys for `resume_window_seconds`.
2. The endpoint reconnects from its new address, repeats the hop handshake and `WhitelistRequest`. A new prefix waits in PENDING_APPROVAL; an approved one is active at once.
3. It opens a new session call with the same `session_alias` and sends a sealed `Resume` with its last received `seq`.
4. The peer checks it, answers with its own `Resume`, and both retransmit from the other's last `seq`. If the window expired, the session closes, requests in progress fail, and the client sends them again as new requests.

