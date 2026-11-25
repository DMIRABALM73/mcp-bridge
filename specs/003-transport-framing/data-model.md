# Data model: Transport and framing: gRPC, WebSocket, CRC, chunks, limits

## TransportLimits (value object, Messaging)

All fields from the limits table with defaults and ranges. `TransportLimits.Default`, `Validate()` (range check, returns errors), `Negotiate(other)` (field-wise minimum).

## ChunkPlan (domain service, Messaging)

`Split(payloadLength, maxChunkBytes) -> [(index, offset, length)]`; `PaddedLength(length) = ceil(length / 256) * 256` when compressed.

## LemMessage (aggregate, Messaging, in memory)

| Field | Rule |
|---|---|
| MessageId | unique per session direction |
| ChunkCount | fixed by first chunk |
| Chunks | index -> bytes; a duplicate index is a protocol error |
| StartedAt | for `reassembly_timeout_ms` |

`Add(chunk)` -> Incomplete, Complete(payload), or Error(code). `IsExpired(now, timeout)`.
