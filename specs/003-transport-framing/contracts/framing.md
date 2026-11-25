# Contract: framing and bindings

- gRPC: `BridgeChannel.Control` and `BridgeChannel.Session`, `stream Frame` both ways; `Frame.stream_id = 0`.
- WebSocket: path configurable (default `/mcpbridge`), subprotocol `mcpbridge.v1` [ASSUMPTION]; each binary message is one `Frame`; `stream_id` 0 is the control stream, odd ids opened by the dialer, even by the listener [ASSUMPTION]; credit updates travel as `HopMessage` on the control stream [ASSUMPTION, needs a proto addition before M3].
- CRC-32C: Castagnoli polynomial 0x1EDC6F41 (reflected 0x82F63B78), init 0xFFFFFFFF, final xor 0xFFFFFFFF. Vectors in `testvectors/crc32c/`.
