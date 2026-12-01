# Tasks: MCP binding and Local Client Event Poll

Spec: [spec.md](spec.md) · Plan: [plan.md](plan.md)

Format: `- [ ] T<feature>-<seq> [P] [US<n>] (M<n>) <what> in <path>`. `[P]` = can run in parallel with the previous task.

## Phase 1: Foundational

- [ ] T005-001 [P] (M1) Test `McpMapper.Classify` for request, response, error, notification, progress, cancelled in `tests/dotnet/McpBridge.Domain.Tests/Messaging/Lem/McpMapperTests.cs`
- [ ] T005-002 (M1) Implement `LemKind`, `LemEnvelope`, `McpMapper` in `src/dotnet/McpBridge.Domain/Messaging/Lem/`
- [ ] T005-003 [P] (M1) Test `Endpoint` allowed clients and reverse-method policy in `tests/dotnet/McpBridge.Domain.Tests/Endpoints/Registry/EndpointTests.cs`
- [ ] T005-004 (M1) Implement `Endpoint`, `EndpointAlias`, `ReverseMethodPolicy` in `src/dotnet/McpBridge.Domain/Endpoints/Registry/`

## Phase 2: US1 stdio

- [ ] T005-005 [US1] (M1) Implement stdio MCP server binding in the client host in `src/dotnet/McpBridge.Client.Host/Features/Stdio/`
- [ ] T005-006 [US1] (M1) Implement Streamable HTTP binding (localhost) in `src/dotnet/McpBridge.Client.Host/Features/StreamableHttp/`

## Phase 3: US2 in-process Node transport

- [ ] T005-007 [US2] (M2) Implement `BridgeClientTransport` per contract in `src/node/packages/emcpc/src/infrastructure/mcp/bridge-client-transport.ts`
- [ ] T005-008 [P] [US2] (M2) Sample: site workflow calling `chat` through the transport in `src/node/packages/emcpc/examples/site-workflow.ts`

## Phase 4: US3 LCP

- [ ] T005-009 [US3] (M1) Implement `LcpService` (Subscribe, hello, token check, rate limit, cursor replay) in `src/dotnet/McpBridge.Infrastructure/Lcp/LcpService.cs`
- [ ] T005-010 [US3] (M1) Implement MCP-proxy LC (stdio and Streamable HTTP to a local server) in `src/dotnet/McpBridge.LocalClient.LlmEngine/Features/McpProxy/`
- [ ] T005-011 [US3] (M1) Refuse LCs on untrusted paths (socket permission or TLS check) in `src/dotnet/McpBridge.Infrastructure/Lcp/LcpTransportGuard.cs`

## Phase 5: US4 Reverse requests

- [ ] T005-012 [US4] (M1) Deny reverse methods unless allowlisted; JSON-RPC error back to the LC in `src/dotnet/McpBridge.Application/Messaging/Lem/RouteReverseRequest/`

## Phase 6: US5 Discovery

- [ ] T005-013 [US5] (M1) Implement `ListEndpointsHandler` filtered by `allowed_clients` in `src/dotnet/McpBridge.Application/Endpoints/Registry/ListEndpoints/`

## Phase 7: Interop and hardening

- [ ] T005-014 (M1) Byte-for-byte pass-through test EC -> local server in `tests/dotnet/McpBridge.Interop.Tests/PassThroughTests.cs`
- [ ] T005-015 [P] (M2) Port `messaging/lem` and `endpoints/registry` to TypeScript in `src/node/packages/core/src/domain/`
- [ ] T005-016 [P] (M2) Node LMCPC LCP over Unix socket / named pipe with `@grpc/grpc-js` in `src/node/packages/lmcpc/src/infrastructure/lcp/`

## MCP profile (ADR 0029)

Added before the plan is revised; the paths are proposals.

- [ ] T005-017 (M1) Read the MCP profile strictly in both stacks (FR-005-48): test an unknown field, each value just outside and at its range, an unknown revision and the unverified warning first, then implement in `src/dotnet/McpBridge.Infrastructure/Messaging/McpProfile/` and `src/node/packages/core/src/infrastructure/messaging/mcp-profile/`, with shared cases in `testvectors/mcp-profile/`
- [ ] T005-018 (M1) Choose the MCP libraries, check on each stack that they support the profile's revision, and record the result in `plugins/mcp/mcp-2026-07-28.json`, the licence notices and the plan (FR-005-48); read the raw schema and the parts listed as not read, and update the profile's sources

## Outdated: do not follow until the plan is revised

ADR 0027, 0028 and 0029 (2026-12-01) changed what these tasks describe. No new tasks replace them yet.

| Task | Why it is outdated |
|---|---|
| T005-001, T005-002 | The message mapping follows MCP revision 2026-07-28: no `initialize`, no batch, cancellation and correlation changed |
| T005-006 | Streamable HTTP needs authorization, origin checks, header checks and POST only |
| T005-009, T005-011 | The local client token and the TLS check are replaced by Noise authentication |
| T005-012 | Servers send no requests; input requests arrive inside results |
| T005-014, T005-016 | They assume the earlier exchange |

FR-005-14 to FR-005-42 have no tasks yet.

## Done when

- Every FR-005-NN has a passing test that names it.
- Both stacks pass the vectors this feature owns.
- `/speckit.analyze` reports no CRITICAL or HIGH findings.
