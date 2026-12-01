# Tasks: End-to-end sessions: sealing, rekey and resume

Spec: [spec.md](spec.md) · Plan: [plan.md](plan.md)

Format: `- [ ] T<feature>-<seq> [P] [US<n>] (M<n>) <what> in <path>`. `[P]` = can run in parallel with the previous task.

## Phase 1: Foundational

- [ ] T004-001 [P] (M1) Test `ChannelName` against `testvectors/channel-name/` in `tests/dotnet/McpBridge.Domain.Tests/Channel/Sessions/ChannelNameTests.cs`
- [ ] T004-002 (M1) Implement `SessionAlias`, `ChannelName` in `src/dotnet/McpBridge.Domain/Channel/Sessions/`
- [ ] T004-003 [P] (M1) Test `BridgedSession` seq rules, rekey thresholds, suspend and resume in `tests/dotnet/McpBridge.Domain.Tests/Channel/Sessions/BridgedSessionTests.cs`
- [ ] T004-004 (M1) Implement `BridgedSession` in `src/dotnet/McpBridge.Domain/Channel/Sessions/BridgedSession.cs`

## Phase 2: US1 End-to-end handshake

- [ ] T004-005 [US1] (M1) Implement `OpenSessionHandler` (EMCPC) and `AcceptSessionHandler` (LMCPC, checks scope and allowed clients) in `src/dotnet/McpBridge.Application/Channel/Sessions/`
- [ ] T004-006 [US1] (M1) Implement `SealedChannel` over Noise transport state in `src/dotnet/McpBridge.Infrastructure/Crypto/Noise/SealedChannel.cs`
- [ ] T004-007 [US1] (M1) Bridge-blindness test: capture everything the bridge sees and assert no plaintext in `tests/dotnet/McpBridge.Interop.Tests/BridgeBlindnessTests.cs`

## Phase 3: US2 Sealed traffic and rekey

- [ ] T004-008 [US2] (M1) Repeat sealed header fields and check them after decrypt in `src/dotnet/McpBridge.Infrastructure/Crypto/Noise/SealedChannel.cs`
- [ ] T004-009 [US2] (M1) Implement rekey signalling in `src/dotnet/McpBridge.Application/Channel/Sessions/Rekey/`

## Phase 4: US3 Resume

- [ ] T004-010 [US3] (M1) Implement `ResumeSessionHandler` and retransmit buffer per session in `src/dotnet/McpBridge.Application/Channel/Sessions/ResumeSession/`
- [ ] T004-011 [US3] (M4) Chaos test: drop and redial from a new address within the window in `tests/dotnet/McpBridge.Interop.Tests/ResumeChaosTests.cs`

## Phase 5: Interop and hardening

- [ ] T004-012 [P] (M2) Port `channel/sessions` domain to TypeScript; pass vectors in `src/node/packages/core/src/domain/channel/sessions/`
- [ ] T004-013 (M2) C# <-> Node interop matrix for E2E sessions in CI in `.github/workflows/ci.yml`

## Phase 6: Node parity

Node application and infrastructure work that [plan.md](plan.md#node-parity) maps. T004-012 ports the domain. Paths named `core/` are under `src/node/packages/core/`. Each task writes its tests first.

### Can be built now

- [ ] T004-014 [US2] (M2) Implement the Node sealed channel (FR-004-05): test a round trip, a repeated message, a skipped message, a changed byte, the largest message that fits and one byte more, and use after a failure first in `core/test/infrastructure/crypto/noise/sealed-channel.test.ts`, then implement `core/src/infrastructure/crypto/noise/sealed-channel.ts` per `contracts/node-sealed-channel.ts`, and add `@mcpbridge/vendor-noise` in `src/node/packages/core/package.json`

### Blocked: do not start

Each waits for the item named. Protocol, ADR and spec change first, then this plan is revised.

- [ ] T004-015 [US1] (M2) **Blocked (T001-050).** Open a session on the external side and verify the peer with its own trust policy (FR-004-01, FR-004-02) in `core/src/application/channel/sessions/open-session/`
- [ ] T004-016 [US1] (M2) **Blocked (T001-050).** Accept a session: check the peer, its API key scope and `allowed_clients` through the Trust and Endpoints application interfaces before the sealed acceptance (FR-004-02, FR-004-03) in `core/src/application/channel/sessions/accept-session/`
- [ ] T004-017 [US2] (M2) **Blocked (RK-1 to RK-3, T001-031).** Signal rekeying inside the sealed stream (FR-004-04, FR-004-07) in `core/src/application/channel/sessions/rekey/`
- [ ] T004-018 [US3] (M2) **Blocked (RS-1, RS-2).** Resume a session as decided (FR-004-08) in `core/src/application/channel/sessions/resume-session/`
- [ ] T004-019 [US1] (M2) **Blocked (after T004-015 and T004-016).** Capture everything the bridge sees between Node endpoints and assert no identity, method or payload byte (FR-004-09) in `core/test/interop/bridge-blindness.test.ts`
- [ ] T004-020 [US2] (M2) **Blocked (wire gap in plan.md).** Check the sealed header values against the visible ones after decryption, and close the session on a mismatch (FR-004-06), testing each value changed, in `core/src/infrastructure/crypto/noise/sealed-channel.ts`

## Node parity coverage

This table covers the Node parity work only.

| Requirement | Node tasks |
|---|---|
| FR-004-01 | T004-015 |
| FR-004-02 | T004-015, T004-016 |
| FR-004-03 | T004-016 |
| FR-004-04 | T004-012, T004-017 |
| FR-004-05 | T004-012, T004-014 |
| FR-004-06 | T004-020 |
| FR-004-07 | T004-017 |
| FR-004-08 | T004-018 |
| FR-004-09 | T004-019 |
| FR-004-10 | T001-022, T004-013 |

## Done when

- Every FR-004-NN has a passing test that names it.
- Both stacks pass the vectors this feature owns.
- `/speckit.analyze` reports no CRITICAL or HIGH findings.
