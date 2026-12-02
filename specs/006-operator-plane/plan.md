# Plan: Operator plane and management surfaces

Spec: [spec.md](spec.md) · Milestone: M1 (CLI), M4 (web UI, MFA) · Stacks: C# (.NET 10, .NET 11), TypeScript (Node 22)

## Summary

Implements FR-006-01 to FR-006-11 in the Operations, Trust context(s). Domain rules are written once per stack with identical tests; wire behaviour is pinned by `testvectors/`.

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
| FR-006-01, 02 | Operations | Infrastructure | `src/dotnet/McpBridge.Infrastructure/Admin/AdminGrpcService.cs` | `packages/core/src/infrastructure/admin/` |
| FR-006-04, 05 | Operations | Domain | `src/dotnet/McpBridge.Domain/Operations/Operators/` | `src/node/packages/core/src/domain/operations/operators/` |
| FR-006-06 | Operations | Domain + Application | `src/dotnet/McpBridge.Domain/Operations/Audit/, src/dotnet/McpBridge.Application/Operations/Audit/RecordDecision/` | `src/node/packages/core/src/domain/operations/audit/` |
| FR-006-07 | Trust | Domain | `src/dotnet/McpBridge.Domain/Trust/Certificates/TrustProfile.cs` | `src/node/packages/core/src/domain/trust/certificates/` |
| FR-006-08, 09 | Operations | Host API | `(C# admin client in McpBridge.Cli)` | `packages/emcpc/src/admin/` |
| FR-006-10 | Operations | Host UI | `src/dotnet/McpBridge.Connector.Host/Features/LocalUi/` | `packages/lmcpc/src/host/ui/` |
| FR-006-11 | Operations | Host CLI | `src/dotnet/McpBridge.Cli/Features/` | `(Node: `mcpbridge` bin in lmcpc)` |

## Data model

See [data-model.md](data-model.md).

## Contracts

- [contracts/admin-extension.proto](contracts/admin-extension.proto)
- [contracts/bridge-admin.d.ts](contracts/bridge-admin.d.ts)

## Research and decisions

| Topic | Decision | Why | Alternatives |
|---|---|---|---|
| Local UI stack | ASP.NET Core minimal API + static page (C#); Fastify + static page (Node) [ASSUMPTION] | Small, bundled with the connector | Blazor, React SPA |
| WebAuthn | Fido2NetLib (C#), `@simplewebauthn/server` (Node) [ASSUMPTION] | Maintained | Custom |
| Admin proto | Extend `Admin` with key, node, session, fallback and audit RPCs (see contracts/admin-extension.proto) | One service for every surface | Separate REST API |

## Risks

- The local UI and WebAuthn library choices marked [ASSUMPTION] above are still open. A library change updates this plan and `Directory.Packages.props` / `package.json` together.
