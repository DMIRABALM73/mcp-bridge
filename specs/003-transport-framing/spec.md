# Feature spec: Transport and framing: gRPC, WebSocket, CRC, chunks, limits

Feature: `003-transport-framing` · Status: Draft · Milestone: M1 (gRPC), M3 (WebSocket) · Owner: David · Created: 2026-11-25
Bounded contexts: Channel, Messaging · Protocol: [mcpbridge-protocol-v0.3](../../docs/protocol/mcpbridge-protocol-v0.3.md)

## Summary

The bridge is a stateless router. Each node holds one gRPC control call, and each bridged session is its own gRPC bidirectional call. HTTP/1.1-only hosts use one WebSocket multiplexed by stream id. Messages carry end-to-end CRCs, are split into sealed chunks, may be compressed with padding, and obey negotiated limits.

## Clarifications

### Session 2026-11-25

- Q: Should `max_message_bytes` be raised now to comfortably fit a 500 MB zip attachment, or kept at today's 64 MiB default? → A: Kept at 64 MiB for the first stage. Text and image payloads under 20 MB are the initial case and fit well within it; large binary attachments (zip and similar, up to 500 MB) are out of scope until more real cases are tested — no raised per-endpoint limit or dedicated large-transfer path is built in this first stage.

### Session 2026-11-26

- Q: Should session tickets (to skip the per-call hop handshake) be built, and if so, what shape? → A: Yes, as a later feature (not scheduled on any milestone yet): a one-time ticket per session, idempotent (presenting it twice is a no-op, never a duplicate accept), bounded by a TTL within which a retry may still use it. This records the agreed shape for whenever it is scheduled; it does not change FR-003-02 (every call still starts its own hop handshake) today.
- Q: Should `max_chunk_bytes`/`max_message_bytes` be a single static ceiling, or support configurable soft/hard limits? → A: Support both, dynamically settable: a soft limit (operator-tunable per deployment, e.g. for a particular workload) and a hard limit (the actual per-host/per-stack safe ceiling T003-022 measures). The hard limit always prevails — a soft limit above it is clamped to it, never honoured as configured.

## User stories

### US1 - Control call with heartbeats (P1)

Every node keeps one `BridgeChannel.Control` call open, with Ping/Pong every 15 s; three misses close it.

**Independent test:** Block Pong for 45 s and check the connection closes and the active-IP entry stops renewing.

**Acceptance scenarios**

1. Given an Active control call, when 3 heartbeats are missed, then the node closes and reconnects with back-off.
2. Given a heartbeat, when it arrives, then the active-IP entry is renewed.

### US2 - Stateless session pairing (P1)

The bridge pairs two `Session` calls by the opaque session alias it issued and copies frames between them.

**Independent test:** Open both session calls, send frames, restart the bridge, and check endpoints resume without the bridge keeping state.

**Acceptance scenarios**

1. Given `SessionReady(alias)` sent to both ends, when both open `Session` calls with that alias, then frames are copied unchanged in both directions.
2. Given only one side connected, when the other side is missing, then the call closes with `PEER_OFFLINE` and no frames are stored.

### US3 - Large messages: chunks, CRC and compression (P1)

A long model answer is split into sealed chunks that verify as they arrive and may interleave with short tool calls.

**Independent test:** Send a 10 MiB payload with a small tool call in between; check both arrive, CRCs match, and the small call is not blocked.

**Acceptance scenarios**

1. Given a payload larger than `max_chunk_bytes`, when sent, then it is split into chunks sharing a `message_id`.
2. Given a reassembled message, when its `payload_crc32c` does not match, then it is dropped, retransmission is requested once, then an MCP error is returned.
3. Given compression enabled for an endpoint, when chunks are sealed, then they are padded to 256-byte buckets and decompression enforces size and ratio caps.

### US4 - WebSocket fallback (P2)

On an HTTP/1.1-only host, one WebSocket carries the control stream and all session streams by `stream_id` with per-stream credit.

**Independent test:** Run the same session tests over WebSocket and compare results with gRPC.

**Acceptance scenarios**

1. Given a WebSocket connection, when two sessions are open, then frames are multiplexed by `stream_id` and each stream respects its credit window.

### US5 - Limits negotiation (P2)

Each side advertises limits; the effective value is the smaller.

**Independent test:** Set different limits on both sides and check `HandshakeResult.limits` holds the minimum.

**Acceptance scenarios**

1. Given two sides with different `max_chunk_bytes`, when the handshake completes, then both use the smaller value.

## Edge cases

- Frame larger than `max_frame_bytes`: rejected before parsing (Protobuf DoS guard).
- Chunks of one message out of order: reassembled by index; duplicate index closes the session with `E2E_FAILED`.
- Incomplete message after `reassembly_timeout_ms`: dropped with `REASSEMBLY_TIMEOUT`, retransmit from last acked seq.
- HTTP/2 Rapid Reset style abuse: cap on concurrent streams and resets per second.
- Some shared hosts cut idle WebSockets after 30-60 s: 15 s heartbeat; reconnect in under 5 s.
- Streaming model output of unpredictable size: `max_chunk_bytes`/`max_message_bytes` MUST be configured within the actual host's capability and stack limits (Node.js heap/`Buffer` ceiling, .NET GC behaviour and gRPC/Kestrel message-size settings), not just against the typical response size, since many concurrent reassembling messages multiply the actual buffered bytes — and the margin is smaller still on constrained shared hosting (009).
- Attachment larger than the 64 MiB `max_message_bytes` default (for example a 500 MB zip): out of scope for the first stage (see Clarifications); it MUST fail with `MESSAGE_TOO_LARGE`, not silently truncate or hang, until a raised limit or dedicated large-transfer path is built.

## Functional requirements

| Id | Requirement |
|---|---|
| FR-003-01 | Each node MUST hold one `BridgeChannel.Control` call per connection; each bridged session MUST be its own `BridgeChannel.Session` call. |
| FR-003-02 | Each call MUST start with its own hop Noise handshake. |
| FR-003-03 | The bridge MUST pair session calls only by the opaque `session_alias` it issued, MUST copy frames unchanged, and MUST NOT store sealed frames when the peer is absent (`PEER_OFFLINE`). |
| FR-003-04 | The WebSocket binding MUST carry one `Frame` per binary message, multiplexed by `stream_id`, with a per-stream credit window. |
| FR-003-05 | Frame-level `crc32c` is OPTIONAL and off by default; `payload_crc32c` and `request_crc32c` inside the sealed header are REQUIRED and MUST be checked after decrypting and reassembling. |
| FR-003-06 | Payloads larger than `max_chunk_bytes` MUST be split into separately sealed chunks with a shared `message_id`; chunks of different messages MAY interleave. |
| FR-003-07 | Incomplete messages MUST be discarded after `reassembly_timeout_ms` with `REASSEMBLY_TIMEOUT`. |
| FR-003-08 | Compression MUST be off by default; when enabled per endpoint (ZSTD, GZIP or LZ4, negotiated in the E2E handshake) chunks MUST be padded to 256-byte buckets, and receivers MUST enforce `max_message_bytes` and `max_decompress_ratio` while decompressing. |
| FR-003-09 | Ping/Pong MUST run every `heartbeat_interval_ms` (default 15 s); three misses MUST close the connection. |
| FR-003-10 | Each side MUST advertise its limits; the effective limit MUST be the minimum of both, within the ranges in the limits table. |
| FR-003-11 | `max_frame_bytes` MUST be checked before parsing; parsers MUST apply a recursion limit. |
| FR-003-12 | Each error code MUST trigger the action in the error table. |
| FR-003-13 | `max_chunk_bytes` and `max_message_bytes` MUST support an operator-set soft limit alongside the host/stack-measured hard limit (T003-022); the effective value MUST be the smaller of the two, and a soft limit configured above the hard limit MUST be clamped to it, never honoured as configured. |
| FR-003-14 | The bridge's HTTPS listener MUST accept only TLS 1.3, on an endpoint set in configuration too. A client that offers only an earlier version MUST be refused. TLS is not identity (Constitution II). |
| FR-003-15 | The bridge's listener MUST NOT remove or turn off the server's default limit on the size of a request body. A body over the limit MUST be refused, and one at the limit accepted. |

## Key entities

- **TransportLimits:** the 15 limits with defaults and ranges; `Negotiate(a, b)` gives the minimum. `max_chunk_bytes`/`max_message_bytes` each carry a soft limit (operator-set) and a hard limit (host/stack-measured, T003-022); `Effective()` is the smaller of the two.
- **LemMessage (reassembly):** message id, expected chunk count, received chunks, first-chunk time.
- **ChunkPlan:** how a payload is cut into chunks of `max_chunk_bytes` with padding when compressed.
- **StreamCredit:** per-stream flow-control window for WebSocket.

## Success criteria

| Id | Measure |
|---|---|
| SC-003-01 | 10 MiB payload round-trip over gRPC on a LAN in under 1 s. [ASSUMPTION] |
| SC-003-02 | A short tool call sent during a 64 MiB transfer completes within 100 ms of sending. |
| SC-003-03 | Zero CRC mismatches over a 24 h soak with 16 sessions. |

## Open questions

- [ASSUMPTION] WebSocket subprotocol name `mcpbridge.v1` (`contracts/framing.md`).
- [ASSUMPTION] WebSocket `stream_id` parity: 0 is the control stream, odd ids opened by the dialer, even by the listener (`contracts/framing.md`).
- [ASSUMPTION] WebSocket credit updates travel as a `HopMessage` on the control stream; needs a proto addition before M3, tracked as T003-015 (`contracts/framing.md`).
- [ASSUMPTION] [TODO: T003-022] Default limits are starting points; tune against real model response sizes. The hard ceiling for `max_chunk_bytes`/`max_message_bytes` is bounded by the actual host's capability and stack limits, not just typical streaming response size — a Node.js process's heap and `Buffer` ceiling, a .NET process's GC behaviour and gRPC/Kestrel message-size settings, tighter still on constrained shared hosting (see 009) — exact ceiling to confirm per host and stack during the M2/M3 spikes.

## Normative source (protocol v0.3, verbatim)

> Copied from `docs/protocol/mcpbridge-protocol-v0.3.md`. If they differ, the protocol doc wins and this copy must be refreshed.

### Transport and framing

The bridge is a stateless router: each node holds one gRPC control call to the bridge, and each bridged session is its own gRPC bidirectional call, so HTTP/2 does the multiplexing and flow control. The bridge forwards sealed frames between matching session calls and buffers nothing beyond what is in flight; retransmit and resume belong to the endpoints.

#### gRPC calls (primary binding)

| Call | Opened by | Per | Carries |
|---|---|---|---|
| `BridgeChannel.Control` | Every node, to the bridge | Connection | Hop handshake, whitelist, registration, `ListEndpoints`, session signalling, heartbeats |
| `BridgeChannel.Session` | EMCPC and LMCPC, to the bridge | Bridged session | Its own hop handshake, then the E2E handshake and sealed LEMs |

- Each call starts with its own hop Noise handshake (a few milliseconds), so a session call is authenticated without trusting the control call. Session tickets to skip this MAY come later.
- The bridge pairs two `Session` calls by the opaque `session_alias` it issued on the control call, then copies frames between them.
- If the other side is not connected, the bridge closes the call with `PEER_OFFLINE`; it never stores sealed frames for later.
- A bridge restart drops calls only; endpoints reconnect and resume (see Session flows), so the bridge can run as several instances behind one DNS name once approvals live in a shared store.

#### WebSocket fallback

For HTTP/1.1-only hosts, one WebSocket connection carries the control stream and all session streams, multiplexed by `stream_id` with a per-stream credit window. This is the only place the protocol does its own multiplexing. Each binary WebSocket message is one `Frame`.

#### Integrity and CRC

- Every frame after the hop handshake is Noise-encrypted with an authentication tag, so corruption and tampering on a hop are already detected. The frame-level CRC-32C is OPTIONAL and off by default.
- **Per message:** `payload_crc32c` over the full plaintext payload, and `request_crc32c` on responses, travel inside the sealed LEM header. The receiving endpoint MUST check them after decrypting and reassembling.
- End-to-end `seq`/`ack` live in the sealed header and drive retransmission after a resume.

#### Compression

- Off by default for every sealed payload. An endpoint MAY enable it per endpoint id (for example bulk model output), and then MUST pad sealed chunks to 256-byte buckets.
- Algorithms: `ZSTD` (preferred), `GZIP`, `LZ4`, negotiated in the E2E handshake payload.
- Receivers MUST enforce `max_message_bytes` on the decompressed size and `max_decompress_ratio` while decompressing.

#### Multipart chunks

- A payload larger than `max_chunk_bytes` is split into chunks sharing a `message_id`, each sealed separately so they verify as they arrive.
- Chunks of different messages MAY interleave on a session, so a long model answer does not block a short tool call.
- Incomplete messages are discarded after `reassembly_timeout_ms` with `REASSEMBLY_TIMEOUT`.
- Engine token streams use many small STREAM_DELTA messages rather than one large chunked message.

#### Keepalive

`Ping`/`Pong` on the control call every `heartbeat_interval_ms` (default 15 s); three misses close the connection. Heartbeats also renew the active-IP entry.


#### Configurable transport limits

Each side advertises its limits in `Hello`; the effective value is the smaller of the two. Operators set them per node in config (for C#, `appsettings.json` section `McpBridge:Limits`; for Node, a JSON or env file).

| Limit | Default | Range | Notes |
|---|---|---|---|
| max_frame_bytes | 1 MiB | 16 KiB – 16 MiB | Header + frame + CRC |
| max_chunk_bytes | 256 KiB | 4 KiB – max_frame_bytes | Payload bytes per LEM chunk |
| max_message_bytes | 64 MiB | up to 4 GiB | Reassembled LEM payload |
| max_streams | 256 | 1 – 65 535 | Concurrent sessions per channel |
| initial_window_bytes | 4 MiB | 64 KiB – 64 MiB | Per-stream flow-control credit |
| reassembly_timeout_ms | 30 000 | 1 000 – 600 000 | Drop incomplete chunked messages |
| heartbeat_interval_ms | 15 000 | 1 000 – 120 000 | Also renews IP whitelist |
| compress_min_bytes | 1 024 | 0 – max_chunk_bytes | Smaller payloads sent raw |
| max_messages_per_second | 500 | 1 – 100 000 | Per node, rate limit |
| whitelist_ttl_seconds | 300 | 30 – 86 400 | Active-IP entry lifetime |
| approval_ttl_days | 30 | 1 – 365 | Operator approval of an address prefix |
| max_decompress_ratio | 100 | 2 – 1 000 | Decompression bomb guard |
| rekey_after_messages | 1 048 576 | 1 024 – 2^32 | E2E key rotation (also after 1 GiB) |
| resume_window_seconds | 300 | 0 – 3 600 | How long endpoints keep session keys for a resume |
| max_pending_per_prefix / total | 4 / 256 | 1 – 1 024 | Connections waiting for approval |

All defaults are starting points for local LLM traffic; tune them against real model response sizes. Streaming responses vary widely in size, so `max_chunk_bytes` and `max_message_bytes` MUST also stay within the actual host's capability and stack limits, not just typical response size: a Node.js process's heap and `Buffer` ceiling, a .NET process's GC behaviour and its gRPC/Kestrel message-size settings, and tighter still on constrained shared hosting.


#### Error codes and required actions

| Code | Scope | Fatal | The receiving node MUST |
|---|---|---|---|
| `UNAUTHENTICATED` | Connection | Yes | Close; log; back off 1 s doubling to 5 min |
| `CERT_INVALID` | Connection | Yes | Close; log; do not retry until config or certificate changes |
| `TRUST_PENDING` | Connection | No | Show warning to operator; wait up to 60 s, then close and retry later |
| `IP_PENDING_APPROVAL` | Connection | No | Show pending state; retry every 30 s up to the approval TTL |
| `IP_DENIED` | Connection | Yes | Close; do not retry from this prefix until an operator changes it |
| `UNSUPPORTED_VERSION` | Connection | Yes | Close; report the versions and features both sides offered |
| `PEER_OFFLINE` | Session | Yes | Keep session keys; retry resume with backoff for `resume_window_seconds` |
| `E2E_FAILED` | Session | Yes | Drop session keys; fail requests in progress; log as security event |
| `RESUME_REJECTED` | Session | Yes | Drop session keys; fail requests in progress; the client sends them again |
| `ENDPOINT_UNKNOWN` | Session | Yes | Refresh `ListEndpoints`; surface to the EC |
| `RATE_LIMITED` | Message | No | Back off per `retry_after_ms` |
| `MESSAGE_TOO_LARGE`, `DECOMPRESS_LIMIT` | Message | No | Drop the message; return an MCP error for that request |
| `REASSEMBLY_TIMEOUT` | Message | No | Drop partial chunks; retransmit from last acked `seq` |
| `CRC_MISMATCH` | Message | No | Drop the message; request retransmission once, then return an MCP error |
| `INTERNAL` | Any | Depends | Log with correlation id; close session if fatal |

