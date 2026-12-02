# Plan: Transport and framing: gRPC, WebSocket, CRC, chunks, limits

Spec: [spec.md](spec.md) · Milestone: M1 (gRPC), M3 (WebSocket) · Stacks: C# (.NET 10, .NET 11), TypeScript (Node 22)

## Summary

Implements FR-003-01 to FR-003-12 in the Channel, Messaging context(s). Domain rules are written once per stack with identical tests; wire behaviour is pinned by `testvectors/`.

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
| FR-003-01..03 | Channel | Infrastructure | `src/dotnet/McpBridge.Infrastructure/Transport/Grpc/BridgeChannelService.cs, SessionPairing.cs` | `packages/bridge/src/infrastructure/transport/` |
| FR-003-04 | Channel | Infrastructure | `src/dotnet/McpBridge.Infrastructure/Transport/WebSocket/` | `packages/bridge/src/infrastructure/transport/websocket/` |
| FR-003-05 | Messaging | Infrastructure | `src/dotnet/McpBridge.Infrastructure/Integrity/Crc32C.cs` | `packages/core/src/infrastructure/integrity/crc32c.ts` |
| FR-003-06, 07 | Messaging | Domain | `src/dotnet/McpBridge.Domain/Messaging/Chunking/` | `src/node/packages/core/src/domain/messaging/chunking/` |
| FR-003-08 | Messaging | Infrastructure | `src/dotnet/McpBridge.Infrastructure/Compression/` | `packages/core/src/infrastructure/compression/` |
| FR-003-09 | Channel | Application | `src/dotnet/McpBridge.Application/Channel/Connections/Heartbeat/` | `src/node/packages/core/src/application/channel/connections/heartbeat/` |
| FR-003-10 | Messaging | Domain | `src/dotnet/McpBridge.Domain/Messaging/Limits/TransportLimits.cs` | `src/node/packages/core/src/domain/messaging/limits/transport-limits.ts` |
| FR-003-12 | SharedKernel | Domain | `src/dotnet/McpBridge.SharedKernel/Errors/` | `packages/core/src/shared-kernel/errors.ts` |
| FR-003-14, 15 | Channel | Host | `src/dotnet/McpBridge.Bridge.Host/Features/Listener/` | Not planned here: the Node bridge has no listener yet |

## Data model

See [data-model.md](data-model.md).

## Contracts

- [contracts/framing.md](contracts/framing.md)

## Research and decisions

| Topic | Decision | Why | Alternatives |
|---|---|---|---|
| CRC-32C (C#) | Own table-driven `Crc32C` (Castagnoli) with SSE4.2 path later | `System.IO.Hashing.Crc32` is IEEE, not Castagnoli | `Crc32.NET` packages |
| CRC-32C (Node) | `@node-rs/crc32` with a pure-JS fallback | Native modules may be blocked on shared hosts | `sse4_crc32` |
| Compression | ZstdSharp, GZip (BCL), K4os LZ4; `node:zlib` (zstd where available), `lz4-napi` | Maintained in both stacks | Brotli (not negotiated) |

## Risks

- A library change updates this plan and `Directory.Packages.props` / `package.json` together.
