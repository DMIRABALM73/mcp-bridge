# Feature spec: MCP binding and Local Client Event Poll

Feature: `005-mcp-binding` · Status: Draft · Milestone: M1 (stdio, proxy), M2 (Node in-process) · Owner: David · Created: 2026-11-25
Bounded contexts: Messaging, Endpoints, Channel · Protocol: [mcpbridge-protocol-v0.3](../../docs/protocol/mcpbridge-protocol-v0.3.md)

## Summary

To the EC the EMCPC is just an MCP server (stdio, Streamable HTTP or an in-process Node transport); to the local MCP server or engine the LC is just an MCP client. One MCP connection maps to one bridged session and JSON-RPC passes through unchanged. The LC receives LEMs from the LMCPC over LCP, a single gRPC bidi stream on a local socket.

## Clarifications

### Session 2026-11-26

- Q: Is "each batch element mapped separately" the right behaviour for MCP batch requests? → A: Yes, confirmed — expected behaviour for a peer-to-peer bridged session: there is no batch-level LEM kind, each array element becomes its own independently mapped LEM per the message mapping table.
- Q: What does local-token rotation actually look like? → A: Each rotation generates a new token from a secure random source, never derived or predictable. Rotation overlaps: the previous token stays valid for a TTL window so an in-flight LC can still retry with it, and the next round's token is already generated and ready before that TTL expires — the same overlap pattern as API key rotation (FR-001) and session tickets (003).

## User stories

### US1 - EC uses a remote local MCP server over stdio (P1)

A desktop agent adds the EMCPC as an MCP server entry and calls tools on a home MCP server.

**Independent test:** Configure a desktop MCP client with the EMCPC stdio command and list tools from the home server.

**Acceptance scenarios**

1. Given an MCP client config entry launching the EMCPC with an endpoint alias, when the client sends `initialize`, then the bridged session opens and capabilities are negotiated end to end.
2. Given a request, when it is sent, then it becomes a REQUEST LEM with a new `message_id` and the MCP `id` untouched inside the payload.

### US2 - Site uses the in-process Node transport (P1)

A Node site imports `BridgeClientTransport` and uses the standard MCP `Client` with no extra process.

**Independent test:** Run the sample site (shared-hosting setup) against a local LMCPC and an echo MCP server.

**Acceptance scenarios**

1. Given `new Client(...).connect(new BridgeClientTransport({ endpoint }))`, when `callTool` runs, then the result arrives with progress notifications as STREAM_DELTA.
2. Given an aborted signal, when it fires, then `notifications/cancelled` becomes a CANCEL LEM and the LC aborts the call.

### US3 - LC receives LEMs over LCP (P1)

An LC on the same machine subscribes over a Unix socket or named pipe with a local token.

**Independent test:** Start LMCPC and an MCP-proxy LC; check that a wrong token is refused and rate limited.

**Acceptance scenarios**

1. Given `LcpHello` with a valid local token, when accepted, then events for its endpoint ids flow down and replies flow up on the same stream.
2. Given a reconnecting LC with `resume_cursor`, then undelivered events are replayed.
3. Given an LC on an untrusted network path, then LMCPC refuses it.

### US4 - Reverse requests are denied by default (P2)

Server-to-client requests such as sampling are refused unless the endpoint allowlists them.

**Independent test:** Send `sampling/createMessage` from the LC and check it is refused.

**Acceptance scenarios**

1. Given no allowlist, when the LC sends `sampling/createMessage`, then the EMCPC returns a JSON-RPC error and the EC is not asked.

### US5 - Endpoint discovery (P2)

An EMCPC lists only the endpoints it is allowed to reach, as opaque aliases with labels.

**Independent test:** Register two endpoints with different `allowed_clients` and list from two clients.

**Acceptance scenarios**

1. Given `ListEndpoints`, then only endpoints whose `allowed_clients` include the caller are returned.

## Edge cases

- MCP batch requests (JSON array): each element mapped separately, as its own LEM.
- Streamable HTTP session closes: `CloseSession` sent.
- LC disconnects mid-request: LMCPC returns an MCP error for in-flight requests after `reassembly_timeout_ms`.
- Very large LC payloads: streamed to the LC in chunks (`LcpEvent.chunk_index`), not reassembled in memory.

## Functional requirements

| Id | Requirement |
|---|---|
| FR-005-01 | The EMCPC MUST offer stdio and Streamable HTTP bindings, and in Node an in-process MCP TypeScript SDK `Transport`. |
| FR-005-02 | One MCP connection (or `Mcp-Session-Id`) MUST map to one bridged session. |
| FR-005-03 | The EMCPC MUST NOT parse or rewrite MCP messages beyond the JSON-RPC `id` and `method` needed for mapping. |
| FR-005-04 | MCP messages MUST map to LEM kinds per the mapping table (REQUEST, RESPONSE with `correlation_id` and `request_crc32c`, NOTIFICATION, STREAM_DELTA for progress, CANCEL for cancelled). |
| FR-005-05 | On CANCEL the LC MUST abort the running engine or server call and send no result. |
| FR-005-06 | `initialize`, its result and `initialized` MUST pass through untouched; closing either end MUST send `CloseSession`. |
| FR-005-07 | Reverse requests (`sampling/createMessage`, `roots/list`, `elicitation/create`) MUST be denied unless allowlisted in the E2E features; the EC SHOULD ask the user before honouring sampling. |
| FR-005-08 | `ListEndpoints` MUST return only endpoints whose `allowed_clients` include the caller, as aliases plus display labels. |
| FR-005-09 | LCP MUST be one gRPC bidi `Subscribe` stream over a Unix socket or named pipe (same host) or authenticated TLS on a trusted LAN; otherwise LMCPC MUST refuse the LC. |
| FR-005-10 | The first LCP message MUST be `LcpHello` with a local token; failures MUST be rate limited. |
| FR-005-11 | The LC MUST check `payload_crc32c`; `LcpAck` MUST echo it. |
| FR-005-12 | LCs MUST support `resume_cursor` replay of undelivered events. |
| FR-005-13 | A JSON-RPC batch request (JSON array) MUST be split into one LEM per array element, each mapped independently per the message mapping table; there is no batch-level LEM kind. |
| FR-005-14 | The local token MUST be generated by LMCPC on first run from a secure random source and stored in the OS secret store. Rotation MUST generate a new random token, not a derived or predictable one, and MUST overlap: the previous token stays valid for a TTL window to let an in-flight LC retry, and the next token MUST already be generated and ready before that TTL expires. |

## Key entities

- **LemEnvelope:** kind, message id, correlation id, CRCs, content type, created at, ttl.
- **Endpoint:** id (private to LMCPC), alias, display label, kind (mcp-proxy, llm-engine), allowed clients, allowed reverse methods.
- **LcSubscription:** lc id, endpoint ids, cursor.
- **LocalToken:** current value, issued at, expires at (rotation TTL), previous value (valid until its own TTL lapses, for in-flight retry), next value (pre-generated, not yet active).

## Success criteria

| Id | Measure |
|---|---|
| SC-005-01 | An unmodified MCP client (stdio) lists and calls tools on a home MCP server through the bridge. |
| SC-005-02 | JSON-RPC bytes received by the local server equal the bytes sent by the EC (byte-for-byte test). |
| SC-005-03 | Cancel reaches the engine within 200 ms on a LAN. |

## Open questions about local clients on other devices (2026-11-30)

- [NEEDS CLARIFICATION] The owner needs IPv6 for local IoT cases, where a client runs on a small single-board computer. When that computer is a separate device, the local client connects over the trusted local network with authenticated TLS. Must that listener accept IPv6, and which address types? Some small networks have only link-local IPv6 addresses; no rule says yet whether the listener accepts them. (Engine connections are a different path: they refuse link-local unless a connection opts in, ADR 0017.)

## Normative source (protocol v0.3, verbatim)

> Copied from `docs/protocol/mcpbridge-protocol-v0.3.md`. If they differ, the protocol doc wins and this copy must be refreshed.

### MCP binding

To the EC, the EMCPC is just an MCP server; to the local MCP server or engine, the LC is just an MCP client. One MCP connection maps to one bridged session, and MCP JSON-RPC passes through unchanged, so the bridge works with any MCP version both ends support.

#### External side: how the EC connects

- **stdio:** the EC launches the EMCPC as a local MCP server process (the usual MCP client config entry), with the endpoint alias as an argument.
- **Streamable HTTP:** the EMCPC listens on localhost and serves the MCP Streamable HTTP transport; each MCP session (`Mcp-Session-Id`) opens one bridged session.
- The EMCPC MUST NOT parse or rewrite MCP messages beyond reading the JSON-RPC `id` and `method` needed for the mapping below.

- **In-process library (Node):** a site or service imports the EMCPC as a module that implements the MCP TypeScript SDK's client `Transport` interface, so application code uses the standard MCP `Client` with no extra process. This is the binding for Node-only hosts such as a site on shared hosting (see the reference deployment, `docs/reference/host-llm-engine-client.md`).

#### Local side: two kinds of LC

| LC kind | Talks to | What it does |
|---|---|---|
| MCP proxy | A local MCP server over stdio or Streamable HTTP | Forwards JSON-RPC unchanged in both directions |
| Engine adapter | A privately hosted LLM engine, through its native or OpenAI-compatible HTTP API | Exposes the engine as MCP tools (for example `chat`, `generate`, `list_models`) and translates calls to the engine's HTTP API |

#### Message mapping

| MCP message | LEM kind | Notes |
|---|---|---|
| Request (has `id` and `method`) | REQUEST | `message_id` new; MCP `id` stays inside the payload |
| Response or error | RESPONSE | `correlation_id` = the request's `message_id`; carries `request_crc32c` |
| Notification | NOTIFICATION | Includes `initialized`, list-changed and log notifications |
| `notifications/progress` | STREAM_DELTA | Engine adapters send token output as progress notifications with partial text |
| `notifications/cancelled` | CANCEL | The LC MUST abort the running engine or server call and send no result |

#### Lifecycle

1. The EC's `initialize` request opens the bridged session (or is the first LEM on a session opened at EMCPC start).
2. `initialize`, its result and `initialized` pass through untouched, so capabilities are negotiated end to end between the EC and the local server or adapter.
3. Closing the MCP connection on either end closes the bridged session with `CloseSession`.

#### Reverse direction

Server-to-client requests (`sampling/createMessage`, `roots/list`, `elicitation/create`) are denied by default. An endpoint MAY allowlist specific reverse methods in its E2E feature list, and the EC SHOULD ask the user before honouring sampling.

#### Endpoint discovery

An EMCPC sends `ListEndpoints` on its control call; the bridge returns only endpoints whose `allowed_clients` include it, as opaque aliases plus a display label the LMCPC chose.


#### Local Client Event Poll (LCP)

- One gRPC bidirectional stream, `Subscribe`, replaces the earlier poll, subscribe and send calls: events flow down to the LC and replies and LC-initiated events flow up on the same stream.
- Transport is a Unix domain socket or Windows named pipe where LC and LMCPC share a machine (file permissions limit who connects), otherwise loopback or LAN with TLS. Both .NET and Node gRPC support Unix sockets.
- The first message is `LcpHello` with a local token; LMCPC rejects anything else and rate-limits failed tokens.
- LMCPC decrypts and reassembles before this hop, which is accepted only when the local machine is already trusted: LC and LMCPC on the same host over a Unix socket or named pipe, or on a trusted LAN over authenticated TLS. Otherwise LMCPC refuses the LC. The LC then sees plain MCP JSON-RPC and checks `payload_crc32c`; `LcpAck` echoes it back.
- A reconnecting LC sends `resume_cursor` and gets undelivered events replayed.
- An LLM adapter LC translates events to the engine's API (its native chat API, or an OpenAI-compatible `/v1/chat/completions`) and streams tokens back as `LEM_KIND_STREAM_DELTA`. It may call only engine URLs from its own config (SSRF guard). The engine address MUST be loopback or private network unless the operator opts that connection in to other addresses (off by default); cloud-metadata addresses MUST always be refused. Unencrypted HTTP MUST NOT leave the local network outside a development environment. The address MUST be checked when the connection opens, and redirects MUST NOT be followed. Compatibility with each client comes from an engine plugin selected by that connection.


#### Concept flow mapped to steps

| Concept flow step | Protocol messages | Steps |
|---|---|---|
| EMCPB↔LMCPC `Start_EMCPC_Connection` | Noise XX hop handshake on the control call | 1–3 |
| EMCPB `Waits_LMCPC_keys`, `Validate_Reject_Keys` | `IdentityPayload` (certificate and API key signatures), `HandshakeResult` | 2–4 |
| Requested whitelist at both ends | `WhitelistRequest` / `WhitelistResult`, operator approval | 5–6, 8–9 |
| EMCPC↔EMCPB `Authenticate_EMCPC_Connection`, `Hear_EMCPC_Connection` | Hop handshake, then `OpenSession` | 8–10 |
| EMCPB `Create_EMCPC_Connection` | `SessionReady`, session calls, E2E handshake | 11–15 |
| EC↔EMCPC `Verify_Client_Keys`, `Validate_CERT`; LMCPC `Request_Validate_CERT` | Each endpoint verifies the other's identity payload and revocation | 13–14 |
| LMCPC↔LC `Listen_LEM_Requests`, `Requets_Authentication` | LCP `Subscribe` opened with `LcpHello` and local token | 16 |
| EMCPB `Transport_LEM`, LMCPC `Sent_LEM` | Sealed `LemChunk`s forwarded unchanged | 18–23 |
| EC `Receive_LEM` | JSON-RPC result from the reassembled, CRC-checked LEM | 24 |

