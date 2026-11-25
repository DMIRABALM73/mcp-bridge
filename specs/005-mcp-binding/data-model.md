# Data model: MCP binding and Local Client Event Poll

## LemEnvelope (value object, Messaging)

| Field | Rule |
|---|---|
| Kind | Request, Response, Notification, StreamDelta, Cancel |
| MessageId | new per LEM |
| CorrelationId | Response only: the request's message id |
| PayloadCrc32C | over the full plaintext, uncompressed |
| RequestCrc32C | Response only |
| ContentType | default `application/mcp+json` |
| TtlMs | optional |

`McpMapper.Classify(jsonRpcBytes)` -> kind + JSON-RPC id/method, reading nothing else.

## Endpoint (aggregate root, Endpoints)

| Field | Rule |
|---|---|
| Id | private to the LMCPC |
| Alias | issued by the bridge on register |
| DisplayLabel, Kind | |
| AllowedClients | set of node ids or client names; empty means none |
| AllowedReverseMethods | default empty |
| Availability | Online, Offline (feature 008) |
