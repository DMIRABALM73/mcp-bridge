# Tasks: Transport and framing: gRPC, WebSocket, CRC, chunks, limits

Spec: [spec.md](spec.md) · Plan: [plan.md](plan.md)

Format: `- [ ] T<feature>-<seq> [P] [US<n>] (M<n>) <what> in <path>`. `[P]` = can run in parallel with the previous task.

## Phase 1: Foundational

- [ ] T003-001 [P] (M1) Test CRC-32C against `testvectors/crc32c/basic.json` in `tests/dotnet/McpBridge.Infrastructure.Tests/Integrity/Crc32CTests.cs`
- [ ] T003-002 (M1) Implement table-driven `Crc32C` in `src/dotnet/McpBridge.Infrastructure/Integrity/Crc32C.cs`
- [ ] T003-003 [P] (M1) Test `TransportLimits` defaults, ranges and negotiation in `tests/dotnet/McpBridge.Domain.Tests/Messaging/Limits/TransportLimitsTests.cs`
- [ ] T003-004 (M1) Implement `TransportLimits` in `src/dotnet/McpBridge.Domain/Messaging/Limits/TransportLimits.cs`
- [ ] T003-005 [P] (M1) Implement `ProtocolErrorCode` and the error-action table in `src/dotnet/McpBridge.SharedKernel/Errors/`

## Phase 2: US1 Control call with heartbeats

- [ ] T003-006 [US1] (M1) Implement `BridgeChannelService.Control` with hop handshake hand-off in `src/dotnet/McpBridge.Infrastructure/Transport/Grpc/BridgeChannelService.cs`
- [ ] T003-007 [US1] (M1) Implement heartbeat scheduler and 3-miss rule in `src/dotnet/McpBridge.Application/Channel/Connections/Heartbeat/`
- [ ] T003-008 [US1] (M1) Implement dialer with back-off 1 s doubling to 5 min in `src/dotnet/McpBridge.Infrastructure/Transport/Grpc/BridgeDialer.cs`

## Phase 3: US2 Stateless session pairing

- [ ] T003-009 [P] [US2] (M1) Test pairing by alias and `PEER_OFFLINE` when one side is absent in `tests/dotnet/McpBridge.Infrastructure.Tests/Transport/SessionPairingTests.cs`
- [ ] T003-010 [US2] (M1) Implement `SessionPairing` (no frame storage) in `src/dotnet/McpBridge.Infrastructure/Transport/Grpc/SessionPairing.cs`

## Phase 4: US3 Chunks, CRC and compression

- [ ] T003-011 [P] [US3] (M1) Test `ChunkPlan` and `LemMessage` reassembly, duplicates and timeout in `tests/dotnet/McpBridge.Domain.Tests/Messaging/Chunking/`
- [ ] T003-012 [US3] (M1) Implement `ChunkPlan`, `LemMessage` in `src/dotnet/McpBridge.Domain/Messaging/Chunking/`
- [ ] T003-013 [US3] (M1) Implement compressors with size and ratio caps, 256-byte padding in `src/dotnet/McpBridge.Infrastructure/Compression/`
- [ ] T003-014 [US3] (M1) Frame vectors (encoded `Frame`, `HopMessage`, `E2eMessage`) in `testvectors/frames/`

## Phase 5: US4 WebSocket fallback

- [ ] T003-015 [US4] (M3) Add credit-update message to the proto (reserved range) and vectors in `proto/mcpbridge/v1/mcpbridge.proto`
- [ ] T003-016 [US4] (M3) Implement WebSocket listener and dialer with `stream_id` mux and credit (C#) in `src/dotnet/McpBridge.Infrastructure/Transport/WebSocket/`
- [ ] T003-017 [P] [US4] (M3) Implement WebSocket listener (bridge) and dialer (lmcpc) in Node with `ws` in `src/node/packages/bridge/src/infrastructure/transport/websocket/`

## Phase 6: US5 Limits negotiation

- [ ] T003-018 [US5] (M1) Advertise limits in identity payload and apply the minimum from `HandshakeResult` in `src/dotnet/McpBridge.Application/Channel/Connections/`

## Phase 7: Interop and hardening

- [ ] T003-019 [P] (M2) Port `messaging/` domain and CRC to TypeScript; pass vectors in `src/node/packages/core/src/domain/messaging/`
- [ ] T003-020 (M1) Cap concurrent streams and resets per second on Kestrel and grpc-js in `src/dotnet/McpBridge.Bridge.Host/Program.cs`
- [ ] T003-021 [P] (M2) Fuzz `Frame` and `HopMessage` parsing in `tests/fuzz/`
- [ ] T003-022 (M2) TODO: measure the safe `max_chunk_bytes`/`max_message_bytes` ceiling for each host and stack under concurrent reassembly — a Node.js process's heap/`Buffer` limits (LMCPC, LC, EMCPC, bridge on managed hosting) and a .NET process's GC behaviour and gRPC/Kestrel message-size settings (Bridge.Host, Connector.Host, Client.Host), tighter still on constrained shared hosting (009); confirm or lower the limits-table defaults in `docs/protocol/mcpbridge-protocol-v0.3.md` and `specs/003-transport-framing/spec.md` accordingly
- [ ] T003-023 (M1) Stop the bridge answering `/healthz` without a credential (Constitution II): decide how health is checked, test the refusal first, then change `src/dotnet/McpBridge.Bridge.Host/Program.cs`
- [x] T003-024 (M1) Require TLS 1.3 and keep the request body limit on the bridge listener (FR-003-14, FR-003-15): test TLS 1.2 refused and TLS 1.3 accepted on a configured endpoint, and a body at and one byte over the limit, first in `tests/dotnet/McpBridge.Bridge.Host.Tests/Features/Listener/BridgeListenerTests.cs`, then implement in `src/dotnet/McpBridge.Bridge.Host/Features/Listener/BridgeListener.cs`

## Done when

- Every FR-003-NN has a passing test that names it.
- Both stacks pass the vectors this feature owns.
- `/speckit.analyze` reports no CRITICAL or HIGH findings.
