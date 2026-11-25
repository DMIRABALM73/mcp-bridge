# Feature spec: Ollama engine adapter, availability and cloud fallback

Feature: `008-engine-adapter-ollama` · Status: Draft · Milestone: M1 (C# adapter), M2 (Node adapter, fallback) · Owner: David · Created: 2026-11-25
Bounded contexts: Endpoints, Messaging · Protocol: [mcpbridge-protocol-v0.3](../../docs/protocol/mcpbridge-protocol-v0.3.md) · Reference: [Hostinger + Ollama](../../docs/reference/hostinger-ollama.md)

## Summary

An engine-adapter LC exposes a local Ollama as four MCP tools (`chat`, `generate`, `embed`, `list_models`) for listed models only, streams tokens as progress notifications, honours cancel, and bounds concurrency. When the home connector is unavailable the endpoint is marked offline; if a cloud option is configured, new jobs switch to it unless marked `localOnly`.

## User stories

### US1 - Chat with streaming (P1)

A site workflow calls `chat` on `ollama-main` and gets partial text and a final answer with token counts.

**Independent test:** Call `chat` against a local Ollama and check progress notifications and final result.

**Acceptance scenarios**

1. Given a listed model, when `chat` is called, then the adapter calls `/api/chat` with `stream: true` and sends progress notifications with partial text.
2. Given an unlisted model or a management call (pull, push, create, copy, delete), then the call is refused.

### US2 - Cancel frees the GPU (P1)

Aborting the call stops generation at home.

**Independent test:** Abort mid-generation and check Ollama stops.

**Acceptance scenarios**

1. Given a running call, when `notifications/cancelled` arrives, then the adapter aborts the Ollama request and sends no result.

### US3 - Fast refusal under load (P1)

With `maxConcurrent` busy and `maxQueue` full, the site gets `RATE_LIMITED` with `retry_after_ms` at once.

**Independent test:** Send 40 parallel calls with maxConcurrent 2, maxQueue 32.

**Acceptance scenarios**

1. Given a full queue, when another call arrives, then it fails immediately with `RATE_LIMITED` and a retry hint.

### US4 - Offline and cloud fallback (P1)

When the home machine is away, jobs do not wait; they switch to a cloud option if configured, except `localOnly` jobs.

**Independent test:** Stop the connector and dispatch a normal and a `localOnly` job.

**Acceptance scenarios**

1. Given the connector is offline and fallback enabled, when a job is dispatched, then it runs on the cloud option and the result has `source: "cloud"`.
2. Given a `localOnly` job, then it fails as offline and never leaves the premises.
3. Given the connector registers again, then new jobs go back to the home engine.
4. Given a connection drop mid-answer, then that job is retried once on the cloud option unless `localOnly`.

### US5 - Jobs for workflows (P2)

The site stores each call as a job and workflows await it; jobs survive restarts.

**Independent test:** Restart the site with queued jobs and check they are re-sent.

**Acceptance scenarios**

1. Given a visitor request, then the site returns a job id at once and never waits for the model.
2. Given queued jobs during a site restart, then they are re-sent when the connector is back.

## Edge cases

- Cold model load: adapter sets `keep_alive` (for example 30 min) for listed models.
- Context or output larger than caps (`numCtxMax`): refused before calling Ollama.
- Ollama not running: endpoint reports unhealthy; jobs follow the offline rule.
- Cloud fallback API key missing from env: fallback disabled with a warning at start.

## Functional requirements

| Id | Requirement |
|---|---|
| FR-008-01 | The adapter MUST expose only the configured tools (`chat`, `generate`, `embed`, `list_models`) and only for listed models. |
| FR-008-02 | Ollama management calls (pull, push, create, copy, delete) MUST NOT be reachable through the bridge. |
| FR-008-03 | The adapter MUST call only the engine URL in its own config (SSRF guard); Ollama MUST stay on 127.0.0.1:11434. |
| FR-008-04 | Streaming output MUST be sent as MCP progress notifications (STREAM_DELTA); the final result MUST include the full answer and token counts. |
| FR-008-05 | On cancel the adapter MUST abort the engine request. |
| FR-008-06 | The adapter MUST enforce `maxConcurrent`, `maxQueue`, context, output and time caps, and refuse excess with `RATE_LIMITED` and `retry_after_ms`. |
| FR-008-07 | The adapter SHOULD set `keep_alive` for listed models. |
| FR-008-08 | When the connector is unavailable the endpoint MUST be marked offline at once and new jobs MUST NOT wait for it. |
| FR-008-09 | If a fallback is configured, new jobs MUST switch to it at dispatch; jobs marked `localOnly` MUST NOT switch and MUST fail as offline. |
| FR-008-10 | Each result MUST carry `source: "local"` or `"cloud"`. |
| FR-008-11 | A job interrupted mid-answer MUST be retried once on the fallback unless `localOnly`. |
| FR-008-12 | The site-side job store MUST hold states `queued`, `running`, `done`, `failed`, `offline` and re-send queued jobs after restart. |

## Key entities

- **EngineAdapterConfig:** engine URL, models, tools, maxConcurrent, maxQueue, numCtxMax, keep alive.
- **DispatchPolicy:** endpoint, when offline (markOffline), fallback (kind, base URL, API key env name, model map).
- **Job:** id, endpoint, tool, arguments reference, state, source, localOnly, attempts, created, finished.

## Success criteria

| Id | Measure |
|---|---|
| SC-008-01 | The 41st call over capacity is refused in under 50 ms. |
| SC-008-02 | Offline switch happens on the next dispatch after `PEER_OFFLINE`, with no job waiting more than 1 s for an offline endpoint. |

## Open questions

- [ASSUMPTION] Fallback provider and model map, per deployment.

## Normative source (protocol v0.3, verbatim)

> Copied from `docs/protocol/mcpbridge-protocol-v0.3.md`. If they differ, the protocol doc wins and this copy must be refreshed.

#### Local side: two kinds of LC

| LC kind | Talks to | What it does |
|---|---|---|
| MCP proxy | A local MCP server over stdio or Streamable HTTP | Forwards JSON-RPC unchanged in both directions |
| Engine adapter | Ollama, an OpenAI-compatible server, Hugging Face TGI or vLLM | Exposes the engine as MCP tools (for example `chat`, `generate`, `list_models`) and translates calls to the engine's HTTP API |

