# ADR 0006: gRPC over HTTP/2 primary, WebSocket fallback; stateless relay

Status: Accepted · Date: 2026-11-25 · Source: David, 2026-11-25

## Decision

`BridgeChannel.Control` per connection and `Session` per bridged session. WebSocket multiplexes by `stream_id` for HTTP/1.1-only hosts. The bridge buffers nothing beyond in-flight frames; resume belongs to the endpoints. LCP is one gRPC bidi stream over a local socket.

## Consequences

- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
- See the protocol text in [docs/protocol](../protocol/mcpbridge-protocol-v0.3.md) for the normative detail.
