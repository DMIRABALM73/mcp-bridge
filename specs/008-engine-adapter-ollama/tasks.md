# Tasks: Ollama engine adapter, availability and cloud fallback

Spec: [spec.md](spec.md) · Plan: [plan.md](plan.md)

Format: `- [ ] T<feature>-<seq> [P] [US<n>] (M<n>) <what> in <path>`. `[P]` = can run in parallel with the previous task.

## Phase 1: Foundational

- [ ] T008-001 [P] (M2) Test `DispatchPolicy.Decide` table and `OnInterrupted` in `tests/dotnet/McpBridge.Domain.Tests/Endpoints/Availability/DispatchPolicyTests.cs`
- [ ] T008-002 (M2) Implement `DispatchPolicy`, `Availability`, `FallbackOption` in `src/dotnet/McpBridge.Domain/Endpoints/Availability/`

## Phase 2: US1 Chat with streaming

- [ ] T008-003 [US1] (M1) Implement tools per `contracts/tools.json` with model allowlist (C#) in `src/dotnet/McpBridge.LocalClient.Ollama/Features/Tools/`
- [ ] T008-004 [US1] (M1) Map Ollama stream to progress notifications in `src/dotnet/McpBridge.LocalClient.Ollama/Features/Streaming/`

## Phase 3: US2 Cancel

- [ ] T008-005 [US2] (M1) Abort Ollama request on cancel in `src/dotnet/McpBridge.LocalClient.Ollama/Features/Cancel/`

## Phase 4: US3 Load limits

- [ ] T008-006 [US3] (M1) Concurrency gate with bounded queue and `RATE_LIMITED` in `src/dotnet/McpBridge.LocalClient.Ollama/Features/Concurrency/`

## Phase 5: US4 Offline and fallback

- [ ] T008-007 [US4] (M2) Implement `DispatchJobHandler` and OpenAI-compatible cloud client in `src/dotnet/McpBridge.Application/Endpoints/Availability/DispatchJob/`
- [ ] T008-008 [P] [US4] (M2) Node: `endpoints/availability` domain and dispatch in `src/node/packages/core/src/domain/endpoints/availability/`

## Phase 6: US5 Jobs

- [ ] T008-009 [US5] (M2) Site job store (SQLite) with restart re-send in `src/node/packages/emcpc/src/jobs/`

## Phase 7: Interop and hardening

- [ ] T008-010 [P] (M2) Node adapter `@mcpbridge/lc-ollama` with the same tools and limits in `src/node/packages/lc-ollama/src/`
- [ ] T008-011 (M2) Model output is untrusted: document validation rules for workflows in `docs/reference/hostinger-ollama.md`

## Done when

- Every FR-008-NN has a passing test that names it.
- Both stacks pass the vectors this feature owns.
- `/speckit.analyze` reports no CRITICAL or HIGH findings.
