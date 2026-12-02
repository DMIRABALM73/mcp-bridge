# Plan: IP whitelist with operator approval

Spec: [spec.md](spec.md) · Milestone: M1 · Stacks: C# (.NET 10, .NET 11), TypeScript (Node 22)

## Summary

Implements FR-002-01 to FR-002-10 in the Trust, Operations context(s). Domain rules are written once per stack with identical tests; wire behaviour is pinned by `testvectors/`.

## Constitution check

| Principle | Complies | Notes |
|---|---|---|
| I. Spec first | yes |  |
| II. Trust is cryptographic | yes | Identity only from Noise + identity payload |
| III. The bridge cannot read | yes | No payload access in bridge paths |
| IV. Humans decide | yes |  |
| V. Domain-driven, layered and traceable structure | yes | See mapping below |
| VI. One wire, two stacks | yes | Vectors listed in tasks |
| VII. Test first | yes |  |
| VIII. Observable without leaking | yes |  |
| IX. Honest about guesses | yes |  |
| X. Comments and documentation earn their place | yes |  |
| XI. Clean by default, never clever | yes |  |
| XII. Formal, named standards; never a guessed one | yes |  |
| XIII. Vendoring is a last resort, and it's never silent | yes | No vendored dependency in this feature |
| XIV. Agnostic by design: products are references, never targets | yes |  |

## Context and layer mapping

| Requirement | Context | Layer | C# location | TypeScript location |
|---|---|---|---|---|
| FR-002-02, 06 | Trust | Domain | `src/dotnet/McpBridge.Domain/Trust/IpApprovals/IpPrefix.cs` | `src/node/packages/core/src/domain/trust/ip-approvals/ip-prefix.ts` |
| FR-002-03..05, 07 | Trust | Domain | `src/dotnet/McpBridge.Domain/Trust/IpApprovals/IpApproval.cs` | `src/node/packages/core/src/domain/trust/ip-approvals/ip-approval.ts` |
| FR-002-01, 03, 04 | Trust | Application | `src/dotnet/McpBridge.Application/Trust/IpApprovals/RequestWhitelist/` | `src/node/packages/core/src/application/trust/ip-approvals/request-whitelist/` |
| FR-002-05, 06 | Trust | Application | `src/dotnet/McpBridge.Application/Trust/IpApprovals/ApprovePrefix/, DenyPrefix/, ListPending/` | `src/node/packages/core/src/application/trust/ip-approvals/` |
| FR-002-08 | Endpoints | Application | `src/dotnet/McpBridge.Application/Endpoints/Registry/RegisterEndpoints/` | `src/node/packages/core/src/application/endpoints/registry/` |
| FR-002-09 | Operations | Application | `src/dotnet/McpBridge.Application/Operations/Audit/RecordDecision/` | `src/node/packages/core/src/application/operations/audit/` |
| FR-002-10 | Hosts | Host / UI | `McpBridge.Cli, McpBridge.Connector.Host` | `packages/emcpc/src/admin, packages/lmcpc/src/host/ui` |

## Data model

See [data-model.md](data-model.md).

## Research and decisions

| Topic | Decision | Why | Alternatives |
|---|---|---|---|
| Pending wait | In-memory waiter keyed by item id, released by the `IpPrefixApproved` event | Keeps the bridge stateless across restarts: items persist, waiters do not | Long-poll from the node |

## Risks

- A library change updates this plan and `Directory.Packages.props` / `package.json` together.
