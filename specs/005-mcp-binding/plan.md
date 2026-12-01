# Plan: MCP binding and Local Client Event Poll

Spec: [spec.md](spec.md) · Milestone: M1 (stdio, proxy), M2 (Node in-process) · Stacks: C# (.NET 10, .NET 11), TypeScript (Node 22)

## Summary

Implements FR-005-01 to FR-005-12 in the Messaging, Endpoints, Channel context(s). Domain rules are written once per stack with identical tests; wire behaviour is pinned by `testvectors/`.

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
| FR-005-01 | Hosts / Infrastructure | Infrastructure | `src/dotnet/McpBridge.Client.Host/, src/dotnet/McpBridge.Infrastructure/Mcp/Bindings/` | `packages/emcpc/src/infrastructure/mcp/bridge-client-transport.ts` |
| FR-005-02..06 | Messaging | Domain + Application | `src/dotnet/McpBridge.Domain/Messaging/Lem/, src/dotnet/McpBridge.Application/Messaging/Lem/MapMcpMessage/` | `src/node/packages/core/src/domain/messaging/lem/, src/node/packages/core/src/application/messaging/lem/` |
| FR-005-07 | Endpoints | Domain | `src/dotnet/McpBridge.Domain/Endpoints/Registry/ReverseMethodPolicy.cs` | `src/node/packages/core/src/domain/endpoints/registry/` |
| FR-005-08 | Endpoints | Application | `src/dotnet/McpBridge.Application/Endpoints/Registry/ListEndpoints/` | `src/node/packages/core/src/application/endpoints/registry/list-endpoints/` |
| FR-005-09..12 | Messaging | Infrastructure | `src/dotnet/McpBridge.Infrastructure/Lcp/LcpService.cs` | `packages/lmcpc/src/infrastructure/lcp/` |

## Data model

See [data-model.md](data-model.md).

## Contracts

- [contracts/bridge-client-transport.ts](contracts/bridge-client-transport.ts)

## Research and decisions

| Topic | Decision | Why | Alternatives |
|---|---|---|---|
| MCP SDK (Node) | `@modelcontextprotocol/sdk` client `Transport` interface | The site keeps the standard `Client` | Custom client |
| MCP (C#) | Pass-through JSON-RPC with `System.Text.Json` reading only `id` and `method` | Keeps version independence | Official C# MCP SDK for the stdio host only, if needed |

## Risks

- A library change updates this plan and `Directory.Packages.props` / `package.json` together.
