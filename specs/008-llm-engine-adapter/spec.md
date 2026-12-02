# Feature spec: LLM engine adapter, availability and cloud fallback

Feature: `008-llm-engine-adapter` · Status: Draft · Milestone: M1 (C# adapter), M2 (Node adapter, fallback) · Owner: David · Created: 2026-11-25
Bounded contexts: Endpoints, Messaging · Protocol: [mcpbridge-protocol-v0.3](../../docs/protocol/mcpbridge-protocol-v0.3.md) · Reference: [shared-host site + home LLM engine](../../docs/reference/host-llm-engine-client.md)

## Summary

An engine-adapter LC exposes a privately hosted LLM engine as four MCP tools (`chat`, `generate`, `embed`, `list_models`) for listed models only, streams tokens as progress notifications, honours cancel, and bounds concurrency. No particular engine is required: a server-style engine, a desktop engine running on the home machine's own OS (Windows, macOS or Linux), or a desktop client fronting a paid subscription is a valid target, as long as the adapter reaches the engine only through its own configured URL and that engine stays off the public network. When the home connector is unavailable the endpoint is marked offline; if a cloud option is configured, new jobs switch to it unless marked `localOnly`. Compatibility is handled by plugins: each connection selects a JSON plugin spec for the client it talks to, and callers see only neutral names.

> **A reference, not a requirement:** the [reference deployment](../../docs/reference/host-llm-engine-client.md#reference-example) names the engine used for worked examples and the first M1 tests, and lists other example engines.

## Clarifications

### Session 2026-11-25

- Q: Is the reference engine a hard requirement for the adapter, or only a descriptive case? → A: Descriptive case only. Any privately hosted LLM engine is a valid connection target, even a desktop client fronting a paid subscription, provided the adapter calls it only through its own configured engine URL, kept off the public network.
- Q: Is the engine limited to server-style runtimes, or does a desktop LLM client on the home machine count too? → A: A desktop engine running locally on the home machine's own OS counts equally, on Windows, macOS or Linux alike. The adapter contract (configured tools, listed models, loopback-or-private-network URL from its own config) is the same regardless of OS or engine.
- Q: Must the engine always be on `127.0.0.1`? → A: `127.0.0.1` is the default for most deployments, but the host is per-connection config: a deployment may point at another private-network address when the engine isn't on the connector's own host. It must still never be a public address (see Session 2026-11-26).

### Session 2026-11-26

- Q: How are differences between engine clients handled? → A: With plugins. Connections are segmented by client compatibility; one plugin interface is resolved by a factory; each client is described by a JSON plugin spec for setup, tuning and open parametrization ([ADR 0018](../../docs/adr/0018-engine-plugins-json-specs-and-factory.md)).
- Q: What happens to tool field names taken from one engine's API? → A: The tool contract uses neutral names (`maxContextTokens`, `maxOutputTokens`, `inputTokens`, `outputTokens`, `text`), and each plugin translates them.
- Q: Where may a private engine run? → A: On this machine, or on a private network: edge, demilitarized zone, bridge network, or a separate station in the same network topology and address space. This replaces the loopback-only behaviour and is fixed by [ADR 0017](../../docs/adr/0017-engine-addresses-loopback-or-private-network.md), which supersedes ADR 0014.
- Q: Are other addresses always refused? → A: They are refused by default. A secure per-connection option, off by default, MUST be able to allow them. Cloud-metadata addresses stay refused either way: no engine runs there, and reaching one can leak the host's credentials.
- Q: Should a call above a context or output cap get `RATE_LIMITED`? → A: No. It is refused before reaching the engine, and `RATE_LIMITED` stays for excess load (FR-008-06 confirmed). The refusal also needs a warning.
- Q: Is the limit warning as built acceptable? → A: Yes, until a more concise specification replaces it. Its format, destination and any repeat limiting stay open to that specification.
- Q: May a connection use unencrypted `http` to a public address? → A: Only in a development environment. Otherwise unencrypted `http` is allowed only on the local network (FR-008-22).
- Q: Should any setting unlock cloud-metadata addresses? → A: No. The restriction stays, with no override ([case analysis](../../docs/security/cloud-metadata-address-analysis.md), option A).
- Q: May a plugin spec file be named for the client it describes? → A: Yes (Constitution XIV, confirmed).
- Q: Are text-only messages and no engine authentication acceptable? → A: Yes, for this stage. Binary data (BLOBs) in messages SHOULD be allowed in the next version increment.

## User stories

### US1 - Chat with streaming (P1)

A site workflow calls `chat` on `llm-main` and gets partial text and a final answer with token counts.

**Independent test:** Call `chat` against a local LLM engine and check progress notifications and final result.

**Acceptance scenarios**

1. Given a listed model, when `chat` is called, then the adapter calls the engine's chat API with streaming on and sends progress notifications with partial text.
2. Given an unlisted model or a management call (pull, push, create, copy, delete), then the call is refused.

### US2 - Cancel frees the GPU (P1)

Aborting the call stops generation at home.

**Independent test:** Abort mid-generation and check the engine stops.

**Acceptance scenarios**

1. Given a running call, when the call is cancelled, then the adapter aborts the engine request and sends no result.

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

### US6 - Add a compatible client without code (P1)

An operator connects a client that speaks a known wire format by writing a JSON plugin spec and a connection.

**Independent test:** Add a spec that declares a new parameter, create a connection, and check the engine request carries it under the client's field name.

**Acceptance scenarios**

1. Given a valid plugin spec, when a connection selects it, then calls are translated with no code change.
2. Given a spec with an unknown field, unknown driver or absolute path, then it is refused when loaded or connected.
3. Given a connection that enables a tool or limit its plugin cannot honour, then the connection is refused before any call.

## Edge cases

- Cold model load: where the engine supports it, the adapter asks it to keep listed models loaded (for example for 30 min).
- A call asking for more than `maxContextTokens` or `maxOutputTokens` allow: refused before calling the engine.
- A client without a model-list operation: `list_models` is answered from the connection's listed models.
- A client with no way to set the context size: `maxContextTokens` is refused as a parameter, and a connection cannot set that limit.
- A host name that resolves to any address the connection may not use: the whole host is refused.
- The opt-in is written as a string or number instead of the boolean `true`: the connection is refused as invalid.
- Engine not running: endpoint reports unhealthy; jobs follow the offline rule.
- Cloud fallback API key missing from env: fallback disabled with a warning at start.
- Any engine, including a desktop client fronting a subscription: the same adapter contract applies (configured tools only, listed models only, engine URL off the public network), and the engine's administrative or management calls MUST NOT be reachable through the bridge.

## Functional requirements

| Id | Requirement |
|---|---|
| FR-008-01 | The adapter MUST expose only the configured tools (`chat`, `generate`, `embed`, `list_models`) and only for listed models. |
| FR-008-02 | The underlying engine's own administrative and management calls (for example pull, push, create, copy, delete) MUST NOT be reachable through the bridge. |
| FR-008-03 | The adapter MUST call only the engine URL in the connection's own config (SSRF guard). The host defaults to `127.0.0.1`, and by default MAY be any host whose addresses are all loopback, RFC 1918 or IPv6 unique local; every other address MUST be refused unless the connection opts in (FR-008-21). Every resolved address MUST be checked when connecting, redirects MUST NOT be followed and no proxy is used ([ADR 0017](../../docs/adr/0017-engine-addresses-loopback-or-private-network.md)). |
| FR-008-04 | Where a call asks for progress, streaming output MUST be sent as MCP progress notifications (STREAM_DELTA); the final result MUST include the full answer and token counts. |
| FR-008-05 | On cancel the adapter MUST abort the engine request. |
| FR-008-06 | The adapter MUST enforce `maxConcurrent`, `maxQueue`, context, output and time caps. Excess load MUST be refused with `RATE_LIMITED` and `retry_after_ms`; a call asking for more context or output than the caps allow MUST be refused before the engine is called. Each such refusal MUST raise a warning that names the connection, the parameter, the requested value and the limit, and MUST NOT include message content. |
| FR-008-07 | The adapter SHOULD ask the engine to keep listed models loaded, where the engine supports it. |
| FR-008-08 | When the connector is unavailable the endpoint MUST be marked offline at once and new jobs MUST NOT wait for it. |
| FR-008-09 | If a fallback is configured, new jobs MUST switch to it at dispatch; jobs marked `localOnly` MUST NOT switch and MUST fail as offline. |
| FR-008-10 | Each result MUST carry `source: "local"` or `"cloud"`. |
| FR-008-11 | A job interrupted mid-answer MUST be retried once on the fallback unless `localOnly`. |
| FR-008-12 | The site-side job store MUST hold states `queued`, `running`, `done`, `failed`, `offline` and re-send queued jobs after restart. |
| FR-008-13 | Tool arguments and results MUST use neutral names. An engine field name sent by a caller MUST be refused. |
| FR-008-14 | Each connection MUST select exactly one plugin spec for the client it is compatible with; connections MUST NOT share settings. |
| FR-008-15 | A plugin spec MUST be a JSON document that states its driver, supported operations, reply mapping and tunable parameters. Adding a client of a known wire format MUST NOT need code. |
| FR-008-16 | A plugin spec MAY declare any further parameter with its type, bounds, default and target field. A caller MUST be able to set only parameters that are declared and marked as settable; a connection MAY tune defaults within the same bounds. |
| FR-008-17 | A plugin spec MUST NOT load code, name a host, use a non-relative path or overwrite a field the driver builds. |
| FR-008-18 | Loading and connecting MUST fail closed on unknown fields, unknown drivers, unsupported enabled tools, limits the plugin cannot enforce and invalid tuned defaults. |
| FR-008-19 | The adapter MUST reach every client through one plugin interface, resolved by a factory from the connection to its spec and then to a built-in driver. |
| FR-008-20 | When a connection caps output, the cap MUST be sent to the engine even if the caller asks for nothing. |
| FR-008-21 | A connection MAY set `allowNonPrivateAddresses` to also reach other unicast addresses. It MUST default to `false`, MUST be settable only in that connection's config, MUST NOT affect other connections, and MUST be warned about at start. Cloud-metadata, unspecified, multicast and reserved addresses MUST be refused even when it is set. The adapter MUST also warn at start about plain `http` beyond loopback. |
| FR-008-22 | Plain `http` MUST be limited to the local network (loopback, private ranges, link-local) unless the process runs in a development environment. The environment MUST come from the process, MUST default to production, and MUST NOT be settable by a connection or plugin spec. It MUST NOT relax any other address rule. |

Added on 2026-12-01 ([ADR 0029](../../docs/adr/0029-mcp-binding-follows-revision-2026-07-28.md)):

| Id | Requirement |
|---|---|
| FR-008-23 | The adapter MUST serve MCP as revision 2026-07-28 describes, with per-request protocol data. It MUST offer `server/discover`, `tools/list` and `tools/call`, declare only the tools capability, mark no parameter to be mirrored into a header, send a cache lifetime of 0 with private scope, and ask the client for no input. No task covers this yet. |
| FR-008-24 | The content of a result in the site job store MUST be erased once delivered, and in any case after `result_retention_seconds` (default 300 s); the job's state MAY stay. This narrows FR-008-12 (spec 005, FR-005-47). No task covers this yet. |
| FR-008-25 | A request waiting in the site job store MUST have a time limit of its own, `queued_request_retention_seconds`: 86 400 by default, from 5 to 86 400. A restart MUST NOT reset it. Its content MUST be erased when the job finishes or the limit passes, from the database and its backups alike, and an expired job MUST NOT be sent. A job record without content, which says such as that it expired, MUST survive restarts for `job_record_retention_days`, 29 by default, and then be erased. This narrows the re-send after restart of FR-008-12. |

## Key entities

- **EngineConnection:** id, plugin spec id, engine URL, listed models, enabled tools, limits (concurrency, queue, request time, context, output), tuned parameter defaults, non-private address opt-in.
- **EnginePluginSpec:** id, label, driver, abort support, operations with reply mapping, parameters.
- **DispatchPolicy:** endpoint, when offline (markOffline), fallback (kind, base URL, API key env name, model map).
- **Job:** id, endpoint, tool, arguments reference, state, source, localOnly, attempts, created, finished.

## Success criteria

| Id | Measure |
|---|---|
| SC-008-01 | The 41st call over capacity is refused in under 50 ms. |
| SC-008-02 | Offline switch happens on the next dispatch after `PEER_OFFLINE`, with no job waiting more than 1 s for an offline endpoint. |

## Open questions

- [ASSUMPTION] Fallback provider and model map, per deployment.
- [ASSUMPTION] The paths and field names in the two shipped plugin specs come from each API's published shape and have not been checked against a running engine (T008-020).
- [ASSUMPTION] The refused cloud-metadata list in ADR 0017 covers the services confirmed so far; each new hosting target needs a check.

## Deferred to the next version increment

- Binary data (BLOBs, for example images) in messages. This stage accepts text only (`role` and `content`) and refuses other fields.
- Engine authentication is not part of this stage. A client that requires an API key cannot be connected yet, and a key must never be written into a plugin spec or connection file.

## Normative source (protocol v0.3, verbatim)

> Copied from `docs/protocol/mcpbridge-protocol-v0.3.md`. If they differ, the protocol doc wins and this copy must be refreshed.

#### Local side: two kinds of LC

| LC kind | Talks to | What it does |
|---|---|---|
| MCP proxy | A local MCP server over stdio or Streamable HTTP | Forwards JSON-RPC unchanged in both directions |
| Engine adapter | A privately hosted LLM engine, through its native or OpenAI-compatible HTTP API | Exposes the engine as MCP tools (for example `chat`, `generate`, `list_models`) and translates calls to the engine's HTTP API |

