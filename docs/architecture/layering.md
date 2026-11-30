# Layers and layered-feature folders

## Dependency rule

```
Hosts ──> Infrastructure ──> Application ──> Domain ──> SharedKernel
   └──────────────────────────────┘ (hosts may reference Application for composition)
```

| Layer | Contains | Must not |
|---|---|---|
| SharedKernel | Ids, `Result`, `Error`, `ProtocolErrorCode`, `IClock`, base types | Reference any other project |
| Domain | Aggregates, entities, value objects, domain events, domain services | Do I/O, read the clock, log, reference Protobuf or frameworks |
| Application | Commands, queries, handlers, ports (interfaces), DTOs | Reference Infrastructure or generated Protobuf |
| Infrastructure | Port implementations: Noise, signatures, gRPC/WebSocket transport, SQLite, logs, engines, secret store, Protobuf mapping | Hold business rules |
| Hosts | `Program.cs` / `main.ts`, DI wiring, config binding, the local UI static files | Hold business rules |

Enforced by `tests/dotnet/McpBridge.Architecture.Tests` (NetArchTest) and `src/node/packages/core/test/architecture.test.ts`.

## Folder shape

Inside each layer the first folder is the bounded context, the second is the feature. A feature folder holds every file that feature needs in that layer.

```
src/dotnet/McpBridge.Domain/
  Trust/
    IpApprovals/        IpPrefix.cs, IpApproval.cs, ApprovalStatus.cs, IpApprovalEvents.cs
    ApiKeys/            ApiKey.cs, ApiKeyId.cs, ApiKeyScope.cs
    Certificates/       TrustLevel.cs, TrustReason.cs, CertificatePin.cs, TrustPolicy.cs
  Channel/
    Sessions/           SessionAlias.cs, ChannelName.cs, BridgedSession.cs
    Connections/        NodeState.cs, NodeConnection.cs
  ...
src/dotnet/McpBridge.Application/
  Trust/
    IpApprovals/
      RequestWhitelist/ RequestWhitelistCommand.cs, RequestWhitelistHandler.cs
      ApprovePrefix/    ApprovePrefixCommand.cs, ApprovePrefixHandler.cs
      ListPending/      ListPendingQuery.cs, ListPendingHandler.cs
    Ports/              IIpApprovalRepository.cs, ...
src/dotnet/McpBridge.Infrastructure/
  Trust/IpApprovals/    SqliteIpApprovalRepository.cs
  Crypto/Noise/         NoiseXxHandshake.cs
  Transport/Grpc/       BridgeChannelService.cs
tests/dotnet/McpBridge.Domain.Tests/Trust/IpApprovals/IpPrefixTests.cs   (same path as the source)
```

TypeScript mirrors the same names in kebab case:

```
src/node/packages/core/src/domain/trust/ip-approvals/ip-prefix.ts
src/node/packages/core/src/application/trust/ip-approvals/approve-prefix/approve-prefix.ts
src/node/packages/lmcpc/src/infrastructure/transport/websocket/...
```

## Infrastructure folders

Infrastructure has two kinds of top-level folder:

- `<Context>/<Feature>/` for adapters that belong to one context (for example `Trust/IpApprovals/InMemoryIpApprovalRepository.cs`).
- Technical folders for adapters shared by several contexts: `Crypto/`, `Transport/`, `Integrity/`, `Compression/`, `Persistence/Sqlite/`, `Logging/`, `Secrets/`, `Lcp/`, `Admin/`, `Protocol/Mapping/`. Inside them, a context subfolder is used when the code is context-specific (`Persistence/Sqlite/Trust/`).

Hosts use `Features/<Feature>/` (for example `McpBridge.Cli/Features/Approvals/`, `McpBridge.Connector.Host/Features/LocalUi/`). A host's static web files go in its `wwwroot/`.

A layer project MAY keep one file at its root that only registers its services (Constitution V).

## Naming

| Kind | C# | TypeScript |
|---|---|---|
| Command | `ApprovePrefixCommand` + `ApprovePrefixHandler` | `approvePrefix(cmd, ports)` in `approve-prefix.ts` |
| Port | `IIpApprovalRepository` in `Application/<Context>/Ports/` | `IpApprovalRepository` interface in `application/<context>/ports.ts` |
| Domain event | `IpPrefixApproved` record | `{ type: "IpPrefixApproved", ... }` |
