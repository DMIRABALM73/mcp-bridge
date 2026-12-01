# Tasks: Operator plane and management surfaces

Spec: [spec.md](spec.md) · Plan: [plan.md](plan.md)

Format: `- [ ] T<feature>-<seq> [P] [US<n>] (M<n>) <what> in <path>`. `[P]` = can run in parallel with the previous task.

## Phase 1: Foundational

- [ ] T006-001 [P] (M1) Test `Operator.Can` against the role table in `tests/dotnet/McpBridge.Domain.Tests/Operations/Operators/OperatorTests.cs`
- [ ] T006-002 (M1) Implement `Operator`, `OperatorRole`, `MfaMethod` in `src/dotnet/McpBridge.Domain/Operations/Operators/`
- [ ] T006-003 (M1) Implement `AuditEntry` and `RecordDecisionHandler` with operator signature in `src/dotnet/McpBridge.Domain/Operations/Audit/, src/dotnet/McpBridge.Application/Operations/Audit/RecordDecision/`
- [ ] T006-004 (M1) Implement Admin gRPC service on Unix socket / named pipe / 127.0.0.1 in `src/dotnet/McpBridge.Infrastructure/Admin/AdminGrpcService.cs`

## Phase 2: US1 CLI

- [ ] T006-005 [US1] (M1) CLI: approvals list/approve/deny, trust accept/reject, keys list/issue/revoke/rotate in `src/dotnet/McpBridge.Cli/Features/`
- [ ] T006-006 [US1] (M1) Check OS admin group membership before any CLI action in `src/dotnet/McpBridge.Cli/Features/Auth/`

## Phase 3: US2 BridgeAdmin TypeScript API

- [ ] T006-007 [US2] (M2) Merge `contracts/admin-extension.proto` into the proto and regenerate in `proto/mcpbridge/v1/mcpbridge.proto`
- [ ] T006-008 [US2] (M2) Implement `BridgeAdmin` per `contracts/bridge-admin.d.ts` in `src/node/packages/emcpc/src/admin/bridge-admin.ts`
- [ ] T006-009 [US2] (M2) Role-matrix tests for every command in `src/node/packages/emcpc/test/admin/bridge-admin.test.ts`

## Phase 4: US3 Local web UI

- [ ] T006-010 [US3] (M4) Serve static UI on 127.0.0.1:8765 with password + TOTP login (C#) in `src/dotnet/McpBridge.Connector.Host/Features/LocalUi/`
- [ ] T006-011 [P] [US3] (M4) Same UI for the Node connector with Fastify in `src/node/packages/lmcpc/src/host/ui/`
- [ ] T006-012 [US3] (M4) Screens: Status, Approvals, Keys and certificates, Endpoints and models, Logs, Settings in `src/dotnet/McpBridge.Connector.Host/wwwroot/`

## Phase 5: US4 MFA and roles

- [ ] T006-013 [US4] (M4) WebAuthn and TOTP verification in `src/dotnet/McpBridge.Infrastructure/Admin/Mfa/`

## Phase 6: US5 Trust profiles

- [ ] T006-014 [US5] (M1) Implement `TrustProfile` and start-up warning for Development in `src/dotnet/McpBridge.Domain/Trust/Certificates/TrustProfile.cs`

## Phase 7: Managed connections (Constitution II; ADR 0027 and 0028)

Pending work. Paths of new features are proposals until the plan is revised.

- [ ] T006-015 [US3] (M1) Stop answering `/api/approvals` and `/api/status` until operator sign-in exists (FR-006-13): test that both are refused first, then change `src/dotnet/McpBridge.Connector.Host/Features/LocalUi/LocalUiEndpoints.cs` and the page that reads them
- [ ] T006-016 [US1] (M1) Add operator sign-in to every Admin call, reads included, and calls to list, add, change and remove allowed origins, authorization servers, identity providers, user grants, approvals for unproven local callers and for mirrored headers, and the hosting proxy choice (FR-006-12, FR-006-13) in `proto/mcpbridge/v1/mcpbridge.proto`, with the protocol's copy, test vectors and generated code
- [ ] T006-017 [US1] (M1) Implement the managed lists with signed audit entries (FR-006-12): test that an unsigned change and a role without the right are refused first, then implement in `src/dotnet/McpBridge.Application/Operations/ManagedAccess/`; needs a signed audit port
- [ ] T006-018 [US1] (M1) Add the CLI actions for the managed lists (FR-006-11, FR-006-12) in `src/dotnet/McpBridge.Cli/Features/ManagedAccess/`
- [ ] T006-019 [US3] (M4) Make the managed lists editable in the management UI (FR-006-12) in `src/dotnet/McpBridge.Connector.Host/Features/LocalUi/` and `src/node/packages/lmcpc/src/host/ui/`
- [ ] T006-020 (M1) Warn about an approval that serves a local caller that proves nothing (spec 005, FR-005-50): test that signing without the shown warning is refused, that every start with an active approval warns, that lists show it, that no byte reaches the stdio protocol output and that no setting turns it off, first, then implement with T006-017 and T006-018

## Done when

- Every FR-006-NN has a passing test that names it.
- Both stacks pass the vectors this feature owns.
- `/speckit.analyze` reports no CRITICAL or HIGH findings.
