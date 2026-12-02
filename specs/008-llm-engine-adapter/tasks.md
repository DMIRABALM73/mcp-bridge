# Tasks: LLM engine adapter, availability and cloud fallback

Spec: [spec.md](spec.md) · Plan: [plan.md](plan.md)

Format: `- [ ] T<feature>-<seq> [P] [US<n>] (M<n>) <what> in <path>`. `[P]` = can run in parallel with the previous task.

## Phase 1: Foundational

- [ ] T008-001 [P] (M2) Test `DispatchPolicy.Decide` table and `OnInterrupted` in `tests/dotnet/McpBridge.Domain.Tests/Endpoints/Availability/DispatchPolicyTests.cs`
- [ ] T008-002 (M2) Implement `DispatchPolicy`, `Availability`, `FallbackOption` in `src/dotnet/McpBridge.Domain/Endpoints/Availability/`

## Phase 2: US1 Chat with streaming

- [ ] T008-003 [US1] (M1) Serve the tools of `contracts/tools.json` through the engine plugin, sending its requests only through the guarded connection (C#) in `src/dotnet/McpBridge.LocalClient.LlmEngine/Features/Tools/`
- [ ] T008-004 [US1] (M1) Add streamed-reply reading to the plugin interface for both framings and map it to progress notifications in `src/dotnet/McpBridge.LocalClient.LlmEngine/Features/Streaming/`

## Phase 3: US2 Cancel

- [ ] T008-005 [US2] (M1) Abort the engine request on cancel in `src/dotnet/McpBridge.LocalClient.LlmEngine/Features/Cancel/`

## Phase 4: US3 Load limits

- [ ] T008-006 [US3] (M1) Concurrency gate with bounded queue and `RATE_LIMITED` in `src/dotnet/McpBridge.LocalClient.LlmEngine/Features/Concurrency/`

## Phase 5: US4 Offline and fallback

- [ ] T008-007 [US4] (M2) Implement `DispatchJobHandler` and OpenAI-compatible cloud client in `src/dotnet/McpBridge.Application/Endpoints/Availability/DispatchJob/`
- [ ] T008-008 [P] [US4] (M2) Node: `endpoints/availability` domain and dispatch in `src/node/packages/core/src/domain/endpoints/availability/`

## Phase 6: US5 Jobs

- [ ] T008-009 [US5] (M2) Site job store (SQLite) with restart re-send in `src/node/packages/emcpc/src/jobs/`

## Phase 7: Interop and hardening

- [ ] T008-010 [P] (M2) Node adapter `@mcpbridge/lc-llm-engine` with the same tools and limits in `src/node/packages/lc-llm-engine/src/`
- [ ] T008-011 (M2) Model output is untrusted: document validation rules for workflows in `docs/reference/host-llm-engine-client.md`

- [x] T008-012 (M1) Allow private-network engine addresses and keep refusing all others, checked at connect time with no redirects or proxy (FR-008-03, ADR 0017); shared vectors in `testvectors/engine/address-policy.json`
- [x] T008-013 (M1) Shared vectors for translating calls and replies in `testvectors/engine/plugin-calls.json`
- [x] T008-014 [US6] (M1) Plugin spec and connection model, strict readers and schema in `plugins/engines/schema/`, both stacks (FR-008-15..18)
- [x] T008-015 [US6] (M1) Plugin interface, factory and the `openai-compatible` and `json-lines` drivers, both stacks (FR-008-19)
- [x] T008-016 [US6] (M1) Neutral parameter translation with limits and open parametrization, both stacks (FR-008-13, 16, 20)
- [x] T008-017 [US6] (M1) Shipped plugin specs in `plugins/engines/` (FR-008-14)
- [x] T008-018 (M1) Adapter start-up loads one connection and its plugin in `src/dotnet/McpBridge.LocalClient.LlmEngine/Program.cs` and `src/node/packages/lc-llm-engine/src/index.ts`
- [ ] T008-019 (M2) Node readers refuse duplicate JSON keys, as the C# readers do, in `src/node/packages/core/src/infrastructure/endpoints/engine-plugins/engine-json-reader.ts`
- [ ] T008-020 (M1) Check each shipped plugin spec against a running engine and correct paths and field names in `plugins/engines/`
- [x] T008-021 (M1) Per-connection `allowNonPrivateAddresses` opt-in, always-refused addresses and start-up warnings, both stacks (FR-008-21, ADR 0017); each address class tested with and without the opt-in
- [ ] T008-022 (next version increment) Specify binary data (BLOB) content in messages, with size limits per spec 003, before any code in `specs/008-llm-engine-adapter/spec.md`
- [x] T008-023 (M1) Warn on every refusal above a context or output cap, both stacks (FR-008-06); tested at the limit and just above it
- [ ] T008-024 (M1) Send adapter warnings to the structured log of spec 007 instead of the console in `src/dotnet/McpBridge.LocalClient.LlmEngine/` and `src/node/packages/lc-llm-engine/src/`
- [x] T008-025 (M1) Limit plain `http` to the local network outside development (FR-008-22), add the two missing metadata addresses, both stacks; vectors in `testvectors/engine/address-policy.json`
- [ ] T008-026 (M2) Specify the address and transport rule for the cloud fallback endpoint, including the metadata lock, before building it (T008-007) in `specs/008-llm-engine-adapter/spec.md`

- [ ] T008-027 (M2) Expire waiting requests, result content and job records in the site job store (FR-008-24, FR-008-25): test limits of 5 and 86 400 s and the values just outside them, a job just under and just over its limit, across a restart, a finished job, that an expired job is not sent, that no content remains in the database or a backup, and that the record stays 29 days and then goes, first in `src/node/packages/emcpc/test/jobs/`, then implement in `src/node/packages/emcpc/src/jobs/`

## Done when

- Every FR-008-NN has a passing test that names it.
- Both stacks pass the vectors this feature owns.
- `/speckit.analyze` reports no CRITICAL or HIGH findings.
