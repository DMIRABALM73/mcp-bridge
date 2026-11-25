# Tasks: IP whitelist with operator approval

Spec: [spec.md](spec.md) · Plan: [plan.md](plan.md)

Format: `- [ ] T<feature>-<seq> [P] [US<n>] (M<n>) <what> in <path>`. `[P]` = can run in parallel with the previous task.

## Phase 1: Foundational

- [ ] T002-001 [P] (M1) Test `IpPrefix` normalisation (/32, /64, mapped IPv6, host bits) and `Contains` in `tests/dotnet/McpBridge.Domain.Tests/Trust/IpApprovals/IpPrefixTests.cs`
- [ ] T002-002 (M1) Implement `IpPrefix` in `src/dotnet/McpBridge.Domain/Trust/IpApprovals/IpPrefix.cs`
- [ ] T002-003 [P] (M1) Test `IpApproval` transitions and expiry in `tests/dotnet/McpBridge.Domain.Tests/Trust/IpApprovals/IpApprovalTests.cs`
- [ ] T002-004 (M1) Implement `IpApproval`, `ApprovalStatus`, events in `src/dotnet/McpBridge.Domain/Trust/IpApprovals/`
- [ ] T002-005 (M1) Implement `PendingGate` with tests for 4 / 256 limits in `src/dotnet/McpBridge.Domain/Trust/IpApprovals/PendingGate.cs`

## Phase 2: US1 First-seen prefix waits for approval

- [ ] T002-006 [P] [US1] (M1) Define `IIpApprovalRepository`, `IActiveIpList`, `IApprovalWaiter` ports in `src/dotnet/McpBridge.Application/Trust/Ports/`
- [ ] T002-007 [US1] (M1) Implement `RequestWhitelistHandler` (observed address wins, pending gate, 60 s wait) in `src/dotnet/McpBridge.Application/Trust/IpApprovals/RequestWhitelist/`
- [ ] T002-008 [US1] (M1) Implement `ApprovePrefixHandler` and `ListPendingQuery` in `src/dotnet/McpBridge.Application/Trust/IpApprovals/ApprovePrefix/, ListPending/`
- [ ] T002-009 [US1] (M1) Implement `SqliteIpApprovalRepository` on table `ip_approvals` in `src/dotnet/McpBridge.Infrastructure/Persistence/Sqlite/Trust/SqliteIpApprovalRepository.cs`
- [ ] T002-010 [US1] (M1) CLI: `mcpbridge approvals list|approve|deny` in `src/dotnet/McpBridge.Cli/Features/Approvals/`

## Phase 3: US2 Operator denies a prefix

- [ ] T002-011 [US2] (M1) Implement `DenyPrefixHandler`; refuse later requests at once in `src/dotnet/McpBridge.Application/Trust/IpApprovals/DenyPrefix/`

## Phase 4: US3 Wider prefix for one node

- [ ] T002-012 [P] [US3] (M1) Test per-node scoping of wider prefixes in `tests/dotnet/McpBridge.Application.Tests/Trust/IpApprovals/ApprovePrefixTests.cs`
- [ ] T002-013 [US3] (M1) Accept `prefixLen` on approve; check node id on lookup in `src/dotnet/McpBridge.Application/Trust/IpApprovals/ApprovePrefix/`

## Phase 5: US4 Renew and idle

- [ ] T002-014 [US4] (M1) Implement active list renewal on heartbeat and idle expiry in `src/dotnet/McpBridge.Infrastructure/Trust/IpApprovals/InMemoryActiveIpList.cs`

## Phase 6: Interop and hardening

- [ ] T002-015 [P] (M2) Port `trust/ip-approvals` domain and handlers to TypeScript with the same tests in `src/node/packages/core/src/domain/trust/ip-approvals/`
- [ ] T002-016 (M1) Mode A: hold LMCPC registrations until approved (`held_for_approval`) in `src/dotnet/McpBridge.Application/Endpoints/Registry/RegisterEndpoints/`
- [ ] T002-017 (M2) EMCPC shows PENDING_APPROVAL and retries every 30 s without losing the request in `src/node/packages/emcpc/src/application/`

## Done when

- Every FR-002-NN has a passing test that names it.
- Both stacks pass the vectors this feature owns.
- `/speckit.analyze` reports no CRITICAL or HIGH findings.
