# Plan: End-to-end sessions: sealing, rekey and resume

Spec: [spec.md](spec.md) · Milestone: M1 (C#), M2 (Node) · Stacks: C# (.NET 10, .NET 11), TypeScript (Node 22)

## Summary

Implements FR-004-01 to FR-004-10 in the Channel and Messaging contexts. Domain rules are written once per stack with identical tests; wire behaviour is pinned by `testvectors/`.

The task list ported only the Node session domain, although this plan maps Node application and infrastructure code too. [Node parity](#node-parity) closes that gap. Only sealing can be built now. The sealed header check, rekeying and resume are **blocked** by open design questions. Opening and accepting sessions are blocked until T001-050 is done.

## Constitution check

"Gated" means that the plan breaks no rule only because the named work stays blocked. It is not a pass for that work.

| Principle | Complies | Notes |
|---|---|---|
| I. Spec first | yes | New tasks cite existing requirements |
| II. Trust is cryptographic | **gated** | The end-to-end identity proof follows [ADR 0030](../../docs/adr/0030-node-identity-after-the-noise-handshake.md), accepted on 2026-12-01. Opening and accepting a session stay blocked in both stacks until T001-050 is done |
| III. The bridge cannot read | yes | Sealing happens only in endpoint code. The blindness test proves it (T004-007, T004-019) |
| IV. Humans decide | yes | Session trust checks use the held checks of spec 001 |
| V. Domain-driven, layered and traceable structure | yes | See mapping below. Channel reaches Trust and Endpoints through their application interfaces only |
| VI. One wire, two stacks | yes | No interop claim before the shared vectors and the matrix pass (T001-022, T004-013) |
| VII. Test first | yes | Each Node task writes its tests first |
| VIII. Observable without leaking | yes | No sealed content or key is logged |
| IX. Honest about guesses | yes | The contract is marked **[ASSUMPTION]** |
| X. Comments and documentation earn their place | yes | |
| XI. Clean by default, never clever | yes | No port is defined ahead of a blocked design |
| XII. Formal, named standards; never a guessed one | yes | Noise revision 34 |
| XIII. Vendoring is a last resort, and it's never silent | yes | This feature uses the copied Noise libraries of ADR 0015 and ADR 0016. Rekeying needs the known-answer test of T001-031 in both stacks first |
| XIV. Agnostic by design: products are references, never targets | yes | |

## Context and layer mapping

TypeScript paths are under `src/node/packages/core/`. C# paths are under `src/dotnet/` unless they start with `tests/`.

| Requirement | Context | Layer | C# location | TypeScript location |
|---|---|---|---|---|
| FR-004-01..03 | Channel | Application | `McpBridge.Application/Channel/Sessions/OpenSession/`, `AcceptSession/` | `src/application/channel/sessions/open-session/`, `accept-session/` |
| FR-004-02 | Trust | Application (used through its interface) | `McpBridge.Application/Trust/Certificates/EvaluatePeer/` | `src/application/trust/certificates/evaluate-peer/` |
| FR-004-03 | Endpoints | Application (used through its interface) | Endpoint lookup for `allowed_clients` | Endpoint lookup for `allowed_clients` |
| FR-004-04 | Channel | Domain | `McpBridge.Domain/Channel/Sessions/ChannelName.cs` | `src/domain/channel/sessions/channel-name.ts` (exists, with a test) |
| FR-004-05, 07 | Channel | Domain | `McpBridge.Domain/Channel/Sessions/BridgedSession.cs` | `src/domain/channel/sessions/bridged-session.ts` |
| FR-004-05, 06 | Channel | Infrastructure | `McpBridge.Infrastructure/Crypto/Noise/SealedChannel.cs` | `src/infrastructure/crypto/noise/sealed-channel.ts` |
| FR-004-07 | Channel | Application | `McpBridge.Application/Channel/Sessions/Rekey/` | `src/application/channel/sessions/rekey/` |
| FR-004-08 | Channel | Application | `McpBridge.Application/Channel/Sessions/ResumeSession/` | `src/application/channel/sessions/resume-session/` |
| FR-004-09, 10 | Channel | Tests | `tests/dotnet/McpBridge.Interop.Tests/` | `test/interop/` |

## Node parity

| Part | Requirements | Task | State | Waits for |
|---|---|---|---|---|
| Domain (already planned) | FR-004-04, 05 | T004-012 | Partly: the channel name exists. The name on rekey and the resume rules are open | RK-1, RS-1, RS-2 |
| Sealed channel | FR-004-05 | T004-014 | Can be built | |
| Sealed header check | FR-004-06 | T004-020 | **Blocked** | The wire gap below |
| Open a session | FR-004-01, 02 | T004-015 | **Blocked** | T001-050 |
| Accept a session | FR-004-02, 03 | T004-016 | **Blocked** | T001-050 |
| Rekey signalling | FR-004-04, 07 | T004-017 | **Blocked** | RK-1 to RK-3, T001-031 |
| Resume | FR-004-08 | T004-018 | **Blocked** | RS-1, RS-2 |
| Bridge blindness with Node endpoints | FR-004-09 | T004-019 | **Blocked** | T004-015, T004-016 |

The questions are in the spec's Open questions, with the [rekey review](rekey-precedence-review.md) and the [resume review](resume-security-review.md). This plan answers none of them. Each answer changes the protocol, an ADR and the spec before a task starts. The C# tasks T004-005, T004-009 and T004-010 wait on the same questions.

**Wire gap found while planning.** FR-004-06 and the protocol (Chunks) require `session_alias`, `message_id`, chunk index and count in the visible envelope and again in the sealed header. In `proto/mcpbridge/v1/mcpbridge.proto`, the sealed `LemChunk` has no `session_alias`, and neither `Frame` nor `HopMessage.e2e` carries any of the four for a chunk. This affects both stacks (also T004-008). The protocol, the `.proto` file and vectors must settle it first. This plan proposes no fields.

Wiring these commands to a Node transport belongs to spec 003, and is not part of this change.

## Data model

See [data-model.md](data-model.md). The Node parity tasks add no aggregate.

## Contracts

- [contracts/node-sealed-channel.ts](contracts/node-sealed-channel.ts): TypeScript signatures for sealing. **[ASSUMPTION]** until built.

No signatures are given for the blocked work. The buildable Node task changes nothing on the wire. The blocked header check waits for a wire change.

## Research and decisions

| Topic | Decision | Why | Alternatives |
|---|---|---|---|
| Rekey trigger | Count messages and bytes per direction in `BridgedSession` | Domain owns the rule; infrastructure only calls `Rekey()` | Time-based rekey |
| Node sealing | Wrap `Transport` of `@mcpbridge/vendor-noise` | It keeps its own nonce counters and offers no way to set them. A repeated or skipped message fails authentication, which closes the channel (FR-004-05) | Sending a counter and comparing it |
| Message size limit (Node) | A sealed Noise message is at most 65 535 bytes, the 16-byte tag included, or sealing fails. The sealed bytes then travel inside a hop message that is sealed again, so the usable size is smaller; spec 003 owns that budget | `MAX_MESSAGE_LENGTH` in the copied library, and `HopMessage.e2e` | Splitting inside the sealed channel; chunking belongs to Messaging (spec 003) |
| Rekey calls (Node) | None until RK-2 is settled | The library can change each direction separately, so either answer can be built | |
| Failed channel | Any failure to open closes the channel for good | The protocol closes the session with `E2E_FAILED`. A failed decrypt does not advance the counter, so the wrapper must not allow a retry | Letting the caller continue |

## Risks

- A library change updates this plan and `Directory.Packages.props` / `package.json` together.
- Dropping a reference does not wipe a key in JavaScript. Key erasure in Node cannot be promised. **[ASSUMPTION]**
- Sealing can be tested over a completed handshake without identities. That proves sealing only, not who the peer is. It must not be wired to a session before T004-015 and T004-016.
- The planned `lem/` vectors have no task, so sealed messages cannot yet be compared across stacks byte for byte. This change does not add that task.
