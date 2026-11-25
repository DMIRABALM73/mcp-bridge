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

## Done when

- Every FR-004-NN has a passing test that names it.
- Both stacks pass the vectors this feature owns.
- `/speckit.analyze` reports no CRITICAL or HIGH findings.
