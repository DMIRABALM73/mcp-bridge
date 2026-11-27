# Tasks: OpenAI-compatible engine plugins (desktop LLM clients)

Spec: [spec.md](spec.md) · Plan: [plan.md](plan.md)

Format: `- [ ] T<feature>-<seq> [P] [US<n>] (M<n>) <what> in <path>`. `[P]` = can run in parallel with the previous task.

## Phase 1: Foundational (built with spec 008, T008-012..018)

- [x] T010-001 (M2) `openai-compatible` driver: call translation, non-streamed replies and tool support checked when connecting, both stacks, in `src/dotnet/McpBridge.Infrastructure/Endpoints/EnginePlugins/` and `src/node/packages/core/src/infrastructure/endpoints/engine-plugins/`
- [x] T010-002 (M2) Baseline plugin spec in `plugins/engines/openai-compatible.json`

## Phase 2: US1 Chat with streaming

- [ ] T010-003 [US1] (M2) Read server-sent event chunks through the plugin interface (extends T008-004) in both drivers' folders
- [ ] T010-004 [US1] (M2) Check the baseline spec against a running OpenAI-compatible engine, including how token counts arrive in streamed replies, in `plugins/engines/`

## Phase 3: US2 Cancel

- [ ] T010-005 [US2] (M2) Close the stream on cancel and honour `supportsAbort` in `src/dotnet/McpBridge.LocalClient.LlmEngine/Features/Cancel/` and `src/node/packages/lc-llm-engine/src/`

## Phase 4: US3 to US5 (reuse only)

- [ ] T010-006 [US3] (M2) Run the FR-008-06 load tests against an OpenAI-compatible connection
- [ ] T010-007 [US4] (M2) Run the FR-008-08..11 offline and fallback tests against an OpenAI-compatible connection

## Phase 5: Per-client specs

- [ ] T010-009 (M2) Plugin specs for the first two desktop clients chosen from the reference deployment's examples, confirmed against the real clients in the M2 spike, in `plugins/engines/`
- [ ] T010-010 [P] (M2) Specs for further clients added as JSON only, once confirmed

## Done when

- Every FR-010-NN has a passing test that names it.
- Both stacks pass the vectors this feature uses.
- No test duplicates FR-008 coverage; this feature's tests exercise only the driver and the plugin specs.
- `/speckit.analyze` reports no CRITICAL or HIGH findings.
