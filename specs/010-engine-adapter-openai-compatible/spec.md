# Feature spec: OpenAI-compatible engine plugins (desktop LLM clients)

Feature: `010-engine-adapter-openai-compatible` · Status: Draft · Milestone: M2 (parity adapter) · Owner: David · Created: 2026-11-25
Bounded contexts: Endpoints, Messaging · Protocol: [mcpbridge-protocol-v0.3](../../docs/protocol/mcpbridge-protocol-v0.3.md) · Reference: [shared-host site + home LLM engine](../../docs/reference/host-llm-engine-client.md)

## Summary

Plugins for engines that speak the OpenAI-compatible HTTP API (`/v1/chat/completions`, `/v1/completions`, `/v1/embeddings`, `/v1/models`). The common case is a desktop LLM client on the home machine or another private-network station, on Windows, macOS or Linux; a headless OpenAI-compatible server fits the same way. The plugins run inside the one engine adapter of `008-llm-engine-adapter`, which owns the plugin interface, factory, address rule, neutral tool contract, dispatch, fallback and job store. This feature adds the `openai-compatible` driver and a JSON plugin spec for each client whose behaviour differs from the baseline. The [reference deployment](../../docs/reference/host-llm-engine-client.md#reference-example) lists example engines.

## Clarifications

### Session 2026-11-25

- Q: Why a separate feature instead of extending 008? → A: The wire format has its own streaming, cancel behaviour and per-client differences, which need their own verification. (Updated 2026-11-26: it is delivered as plugins inside the 008 adapter, not as a second adapter project; [ADR 0018](../../docs/adr/0018-engine-plugins-json-specs-and-factory.md).)
- Q: Does every desktop LLM client support all four tools the same way? → A: No. Each client's plugin spec lists the operations it supports; a tool outside them is refused instead of guessed.

## User stories

### US1 - Chat with streaming (P1)

A site workflow calls `chat` on an OpenAI-compatible endpoint and gets partial text and a final answer.

**Independent test:** Call `chat` against a local OpenAI-compatible server and check progress notifications and final result.

**Acceptance scenarios**

1. Given a listed model, when `chat` is called, then the adapter calls `/v1/chat/completions` with `stream: true` and sends progress notifications with partial text.
2. Given an unlisted model, then the call is refused.
3. Given a connection that enables a tool its plugin spec does not list (for example `embed` on a client with no embeddings operation), then the connection is refused before any HTTP call.

### US2 - Cancel frees the engine (P1)

Aborting the call stops generation, where the specific client supports it.

**Independent test:** Abort mid-generation against a client that supports stream abort, and one that does not.

**Acceptance scenarios**

1. Given a running call on a client that supports abort, when the call is cancelled, then the adapter closes the stream and sends no result.
2. Given a client with no abort support (its plugin spec says `supportsAbort: false`), then the adapter stops forwarding progress and lets the local request finish unused, documented as a known limitation, not a bug.

### US3 - Fast refusal under load (P1)

Same concurrency and queue caps as FR-008-06, enforced per endpoint regardless of engine kind.

**Independent test:** Send parallel calls past `maxConcurrent`/`maxQueue` against this adapter.

**Acceptance scenarios**

1. Given a full queue, when another call arrives, then it fails immediately with `RATE_LIMITED` and a retry hint.

### US4 - Offline and cloud fallback (P1)

Reuses FR-008-08..11 unchanged: this adapter only reports `Availability` to the shared domain model; it does not re-implement offline detection or fallback.

**Independent test:** Stop the local client's server and dispatch a job; confirm the same offline and fallback behaviour as any 008 connection.

**Acceptance scenarios**

1. Given the local client's HTTP server is unreachable, then the endpoint is marked offline through the same `EndpointOffline` event FR-008-08 already defines, with no adapter-specific offline logic.

### US5 - Jobs for workflows (P2)

Reuses FR-008-12's job store unchanged.

**Independent test:** Restart the site with queued jobs targeting this adapter's endpoint; confirm re-send behaviour matches 008.

**Acceptance scenarios**

1. Given a visitor request, then the site returns a job id at once, same as any other endpoint kind.

## Edge cases

- Embeddings not supported (some local engines): the plugin spec has no `embed` operation, so a connection cannot enable it.
- Model listing not supported or static (some desktop clients expose only the one loaded model): the plugin spec has no `list_models` operation, and the tool is answered from the connection's listed models.
- No true stream abort (some local engines): documented per US2; the connection is dropped locally but the engine keeps generating until its own timeout.
- Desktop app not running or its local server toggle is off: same as any engine not running: the endpoint reports unhealthy, jobs follow the shared offline rule (FR-008-08).
- Engine on another private-network station, container bridge, DMZ or edge host: valid within the address rule, including its opt-in, of [ADR 0017](../../docs/adr/0017-engine-addresses-loopback-or-private-network.md).
- Token counts missing or named differently per client: `inputTokens` and `outputTokens` are mapped by the plugin spec and MAY be absent.

## Functional requirements

| Id | Requirement |
|---|---|
| FR-010-01 | The `openai-compatible` driver MUST serve the 008 tool contract over server-sent event streams, with paths and field mapping taken from the plugin spec. |
| FR-010-02 | A client whose operations, paths, fields or abort support differ from the baseline MUST have its own plugin spec; a tool outside it MUST be refused before any HTTP call. |
| FR-010-03 | Connections MUST follow the engine address rule of FR-008-03. |
| FR-010-04 | Where a call asks for progress, streaming output MUST be sent as MCP progress notifications; the final result MUST include the full answer, and token counts when the engine reports them. |
| FR-010-05 | On cancel, the adapter MUST close the engine connection at once; if the plugin spec says the client cannot abort, continued generation is a documented limitation, not a defect. |
| FR-010-06 | Limits MUST follow FR-008-06 and FR-008-20. A limit the plugin cannot enforce MUST make the connection invalid. |
| FR-010-07 | The plugins MUST NOT re-implement offline detection, cloud fallback or the job store: the adapter reports availability through the model built for FR-008-08..12. |
| FR-010-08 | Administrative or model-management calls a client exposes beyond the four tools MUST NOT be reachable through the bridge, as in FR-008-02. |

## Key entities

- **EngineConnection** and **EnginePluginSpec:** defined by spec 008. This feature adds no new entity.

## Success criteria

| Id | Measure |
|---|---|
| SC-010-01 | A call to a tool the connection does not enable is refused in under 10 ms, with no HTTP call to the engine. |
| SC-010-02 | The same offline/fallback acceptance tests written for FR-008-08..11 pass unmodified against this adapter's endpoint. |

## Open questions

- [ASSUMPTION] Which desktop clients are tested for the first release, chosen from the reference deployment's examples; others added as plugin specs without new FRs.
- [ASSUMPTION] Exact field names each client's OpenAI-compatible server uses for usage/token counts; confirmed per client during the M2 spike.

## Normative source (protocol v0.3, verbatim)

> Copied from `docs/protocol/mcpbridge-protocol-v0.3.md`. If they differ, the protocol doc wins and this copy must be refreshed.

#### Local side: two kinds of LC

| LC kind | Talks to | What it does |
|---|---|---|
| MCP proxy | A local MCP server over stdio or Streamable HTTP | Forwards JSON-RPC unchanged in both directions |
| Engine adapter | A privately hosted LLM engine, through its native or OpenAI-compatible HTTP API | Exposes the engine as MCP tools (for example `chat`, `generate`, `list_models`) and translates calls to the engine's HTTP API |
