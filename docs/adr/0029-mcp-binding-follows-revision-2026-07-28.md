# ADR 0029: The MCP binding follows MCP revision 2026-07-28, at the minimum its schema allows

Status: Accepted · Date: 2026-12-01 · Source: David, 2026-12-01

## Owner's rulings (2026-12-01)

1. The MCP assumptions were made without enforcing the rules and specifications of revision 2026-07-28. **Any documentation and rules that do not match it are outdated.**
2. Compatibility with older MCP clients and servers has no meaning: the project is before MVP (Constitution XV).
3. **Create the minimum by schema defaults.**
4. `x-mcp-header` must be properly sanitized and stripped of sensitive information, as the standard states, and be allowed only if a specific LLM needs it on its local client.
5. Saved results should live a short time. They must be returned to the base LLM context, or be asked for as a retrieval (RAG) document. That is not a stated feature, only the possible consequence.
6. What could not be fetched or was read only as a summary, and the unchecked library support, must be recorded in a JSON configuration file, not hard-coded.
7. The reading of ruling 5 below is correct. Result content stays out of long-term logs, and the user must provide a store location.
8. The header approval limits are accepted. This needs to be handled by capability increments.
9. Optional payload logs also expire quickly: there is no reason to keep them except that the user requires it. The default is 29 days, and the user can configure it.
10. Agreed: long-term logs hold no content; logs are diagnostic data.
11. The user must say where results are kept, and ensure proper accessibility and permissions. The recommendations on control of the location are agreed.
12. When saving fails, the user is warned immediately, and the required log entry is made.
13. Agreed: there is no retrieval service. It can be done only on the user's side, with a store location the user provides; otherwise the bridge process would expose sensitive data.
14. Agreed: the external MCP service saves results for external users and the local client for local users; request content, prompts included, stays out of long-term logs; waiting requests have a time limit of their own and are erased when finished or expired.
15. **The user saves results**: the user's own application, and no bridge component. This replaces who saves in ruling 14. What rulings 11 and 12 say about location, permissions, the immediate warning and the failure log is then the task of the user's application and the user, not of the bridge.
16. A waiting request may wait from 5 seconds to 24 hours, 24 hours by default. A job record without content survives restarts for 29 days by default. Optional payload logs last 29 days by default and at most 90.

Rulings 1 and 2 settle which revision is served. The rest of this record applies rulings 3 to 16. Where the schema does not settle a point, this record decides it.

## Acceptance

On 2026-12-01 the owner accepted this record with its remaining details: the bridged session design, the rules for mirrored headers, the timer details, and the known gap against MCP for tools that use mirrored headers. Acceptance is not readiness to ship, and it does not make the implementation conform to the revision: the MCP profile stays `unverified` until what it lists is checked. Specs and plans treat this record as settled. Reopening it needs a new ADR that supersedes this one.

## What is outdated

From the revision's [changelog](https://modelcontextprotocol.io/specification/2026-07-28/changelog) and pages, read on 2026-12-01.

| Earlier rule here | Revision 2026-07-28 |
|---|---|
| One MCP connection or `Mcp-Session-Id` maps to one bridged session | No protocol sessions. An open connection or process is not a conversation. State across requests travels as explicit handles that the client passes ([basic](https://modelcontextprotocol.io/specification/2026-07-28/basic/index)) |
| `initialize` opens the session and passes through | No handshake. Every request carries its protocol version and client capabilities in `_meta`; servers must offer `server/discover` ([versioning](https://modelcontextprotocol.io/specification/2026-07-28/basic/versioning)) |
| Any MCP version that both ends support | A modern server and an older client do not work together unless one supports both eras |
| A JSON-RPC batch is split into one message each | A body or line is a single message; the pages read allow no batch |
| The server sends `sampling/createMessage`, `roots/list` and `elicitation/create` | Servers send no requests. They ask inside a result that needs input, and the client retries ([multi round-trip requests](https://modelcontextprotocol.io/specification/2026-07-28/basic/patterns/mrtr)). Roots, sampling and logging are deprecated |
| `notifications/cancelled` cancels | On Streamable HTTP, closing the response stream cancels. On stdio, the notification cancels ([cancellation](https://modelcontextprotocol.io/specification/2026-07-28/basic/patterns/cancellation)) |
| A GET stream, and resuming a stream | POST only; GET and DELETE get 405; no `Last-Event-ID`. A broken request is sent again with a new id ([Streamable HTTP](https://modelcontextprotocol.io/specification/2026-07-28/basic/transports/streamable-http)) |
| The EMCPC reads only the `id` and `method` | An HTTP server must check `MCP-Protocol-Version`, `Mcp-Method`, `Mcp-Name` and mirrored parameter headers against the body, and refuse a mismatch |
| Tool progress is always sent | Progress is sent only for a request that asked for it with a progress token |
| `ping` | Removed |

## Decision

The bridge serves MCP revision 2026-07-28 only. A request of an older revision, `initialize` included, is refused with the unsupported version error, which names the supported versions.

### The minimum

In the [schema](https://modelcontextprotocol.io/specification/2026-07-28/schema), every client and server capability is optional, an absent one is not offered, and an empty set is valid. Only `server/discover` and the base protocol are mandatory for a server. The bridge adds no capability of its own and switches nothing on.

| Area | Schema default or rule | Bridge minimum |
|---|---|---|
| `server/discover` | Mandatory. Its result needs `resultType`, `supportedVersions`, `capabilities` (may be empty), `ttlMs` and `cacheScope` | Passes through; the local side answers |
| Ordinary requests, tools included | A server declares what it offers | Pass through unchanged. The bridge needs no logic of its own for them |
| Result type | A server of this revision must send it | A result is accepted only as `complete`. A missing, unknown or other type is refused with an error in its place |
| Input requests (sampling, roots, elicitation) | Off unless the client declares the capability | **None is allowed.** The connector side refuses every result that asks for input, whatever the client declared, and every request that carries input responses or request state. Allowing a kind is later work |
| `requestState` | Optional text that the server must treat as untrusted; tying it to a user is recommended | It never reaches a client or returns, because of the row above |
| Tasks extension | Off unless both sides declare it | Not supported: its methods are refused as unknown, and a task result is refused |
| Subscriptions | A filter left out is not subscribed, and a server sends only what was asked | `subscriptions/listen` passes through as an ordinary long request. It ends with its token. The bridge adds nothing |
| Progress | No token, no progress | Passes through when asked for |
| Log level | Absent means no log messages; deprecated | Passes through; the bridge adds none |
| Caching | A missing `ttlMs` is read as 0. No default is stated for `cacheScope`, and no longest retention | The bridge caches nothing and passes both unchanged, except as the header rules below say. Delivery copies are under Saved results |
| Mirrored parameter headers (`x-mcp-header`) | A server need not use them; absent means no header. An HTTP client must support them | **Off by default.** Allowed only by the approval below. A tool without it is left out of the tool list, and a call to it is refused with a logged warning |
| Request ids and progress tokens | A sender must not reuse an id while its request is unanswered; a progress token is unique among active requests | Towards a local server, the MCP proxy is the sender. It **never changes an id**. It answers with an error a request whose id or progress token matches one still unanswered. The client may send it again with a new id |
| Engine adapter | | Offers `server/discover`, `tools/list` and `tools/call`, declares only `tools`, and sends `ttlMs` 0 and `cacheScope` `private` |

The bridge does not use MCP's own custom authentication option and builds nothing new on deprecated features.

### Mirrored parameter headers (ruling 4)

**Allowing them.** They are denied by default. They are allowed only when a specific LLM needs them on its local client, and only by a signed operator decision through the Admin interface, recorded in that client's host profile. As the owner accepted (ruling 8), one approval covers one client, one endpoint and one tool, and lists each parameter, its place in the arguments, its type and its header name. The tool is offered to that client only. If the local server's tool definition differs from the approval, the tool is refused until it is approved again. The approval is therefore the tool definition that each side checks and sets headers from, so neither depends on having seen a tool list. A profile alone allows nothing.

**What the standard says about sensitive values.** The [tools page](https://modelcontextprotocol.io/specification/2026-07-28/server/tools) says that server developers **SHOULD NOT** mark passwords, API keys, tokens or personal data, because intermediaries see header values. It does not tell a bridge to remove or hide them. This project makes it a MUST of its own:

- A header cannot be dropped while its value stays in the body: the standard makes the receiving server refuse that. So **a tool with a sensitive marked parameter is not offered at all**, whatever its approval.
- The bridge refuses, even with an approval, a parameter or header name that suggests a password, secret, token, key, credential, authorization, cookie or session, and a parameter whose schema marks it as a password or write-only. It refuses a call whose value to be mirrored looks like a signed token or a private key.
- The bridge cannot reliably find personal data. The operator who approves a parameter states that it carries none.
- Mirrored values, `Mcp-Name` included, are never logged. `Mcp-Name` is included because it can carry a resource address; the standard says nothing about it.

**Sanitizing**, as the [Streamable HTTP page](https://modelcontextprotocol.io/specification/2026-07-28/basic/transports/streamable-http) says:

- A header name must be a non-empty HTTP token without control characters, unique regardless of case. Only integer, string and boolean parameters reached through `properties` alone may be marked, and integers stay within the safe range. A tool that breaks any of these is left out, approved or not.
- A value goes as it is only when it is visible ASCII with inner spaces. Anything else, a tab, outer spaces and text that looks like the encoding marker included, is sent as `=?base64?…?=` of its UTF-8 form. Booleans are `true` or `false`. An absent or null value sends no header.
- A server decodes before it compares, compares integers as numbers, header names regardless of case and values exactly. Any invalid character or mismatch is refused with status 400 and error -32020. A value in the body without its header is refused.
- The standard states no length limit. Here: names of at most 64 characters, 1 KiB for each encoded value and 8 KiB for all mirrored headers of a request; more is refused.
- **No inbound header is copied onward.** The MCP proxy builds every header from the message body and the approval. The EMCPC refuses an `Mcp-Param-` header that no approval of that caller names. The refusal is this project's rule; the standard tells only intermediaries to pass unknown ones on.
- When the connector side leaves tools out of a list, the list it sends MUST be marked `cacheScope` `private`. A filtered list left `public` could be served to another caller.

**What remains of the gap.** The standard says that an HTTP client must support these headers. The bridge does so only for approved tools, by operator policy. Elsewhere it does not meet that rule.

### Capability increments (ruling 8)

The bridge starts at the minimum above and grows **one capability at a time**.

- Each increment is named, says why it is needed (Constitution XV), has its own tests for the refused case and the accepted one, and can be withdrawn without touching the others.
- An increment that allows something at run time is a signed operator decision. One approval of a mirrored header, for one client, endpoint and tool, is one increment. A changed tool definition is a new one.
- Nothing grows by itself: not from a tool list, a message, a host profile or an edit of the MCP profile.
- An increment that the profile's schema or a requirement refuses today needs the requirement, the schema and, where one is reopened, a decision record changed first.

### Saved results (ruling 5)

As the owner confirmed (ruling 7): a copy of a result that the bridge keeps exists only to return it into the context of the LLM that asked. Whatever is needed for longer is not the bridge's to keep: the LLM or its application asks for it as a retrieval (RAG) document, from a source outside the bridge. **The bridge offers no such feature**, builds no index and serves no saved result to another request.

| Copy | Rule |
|---|---|
| Frames kept to resend after a dropped connection | As today: no longer than `resume_window_seconds` (default 300) |
| Events kept for a local client to resume | No limit was stated. Now no longer than `result_retention_seconds` (default 300, range 0 to 3 600) |
| Results in a job store (spec 008, FR-008-12) | The result's content is erased once delivered, and in any case after `result_retention_seconds`. The job's state may stay |
| Requests waiting in a job store | A limit of their own, `queued_request_retention_seconds`: 86 400 by default, from 5 to 86 400 (ruling 16). It runs from when the request was queued, and a restart does not reset it. The content is erased when the job finishes or the limit passes, and an expired job is not sent. |
| Job record, without content | Says what happened, such as `expired`. Survives restarts for `job_record_retention_days`, 29 by default (ruling 16). |
| MCP result caching | None, as above |

A copy is erased as soon as delivery is acknowledged, returns only to the same caller, only while that caller still has access, and is never reused for another request. The bridge's own copies stay in memory and never reach a log. After they expire, the request is sent again. The job store, which must survive a restart, is the one that may use disk.

#### Long-term logs and saving results (rulings 7 and 10 to 16)

**In the logs**

- **Logs are diagnostic data**, never a store of content. Request content, prompts included, stays out of long-term logs.
- **Result content never goes into a node's logs or its long-term storage**, even when an operator has switched on redacted payload logging. Metadata about a result may be logged.
- **Optional payload logs** are off unless the user requires them. What they hold is erased after `payload_log_retention_days`: 29 by default, which the user can set from 1 up to 90. Result content stays out of them.
- Erasing must not break the log's tamper evidence, since each log line is chained to the one before it. So payload content is kept apart from the chained line, which holds only a keyed hash of it. Erasing the content leaves the chain whole. Copies in files, the database and backups expire together.

**Saving results is the user's own**

- **No bridge component saves a result** beyond the delivery copies above, and none writes one to a user's storage. The bridge has no setting for a store location.
- A user who wants to keep results does it in **their own application**. The user chooses where and ensures that the place has proper accessibility and permissions.
- The documents MUST tell users this, and advise their application to take the location only from its own settings, never from a request or model output, to keep users' results apart, and on a failed save to warn the user at once and log it without content. The bridge cannot enforce or see any of it.
- Nothing in the bridge reads saved results, indexes them or serves from them. Retrieval (RAG) happens only on the user's side: doing it in the bridge process would expose sensitive data there.

### Bridged sessions without MCP sessions

MCP has no schema default for this, since the bridged session is the bridge's own.

- A **bridged session** is the bridge's own encrypted channel between the EMCPC and the LMCPC. It is not an MCP session and holds no MCP state.
- The EMCPC keeps at most one for each **caller** and endpoint. The caller is the validated user (issuer and subject). Where an operator has approved an endpoint for a local caller that proves nothing (ADR 0028), the caller is that local process.
- The first request opens it. It carries many requests at once, each on its own. Neither a connection nor a process is treated as a conversation.
- It closes after `mcp_bridged_session_idle_seconds` (default 300, range 30 to 3 600) with no request in progress, when the caller's access is removed, or when the channel fails.
- A token's expiry ends and cancels that request's response, not the bridged session. A bridged session is never shared between users.
- If it cannot be resumed, requests in progress fail, and the client sends them again as new requests.

### Messages

- One JSON-RPC message in each LEM. A batch is refused.
- A result, and every notification that belongs to a request, carries that request's LEM `message_id` as `correlation_id`, so that it returns on the right response.
- A cancellation reaches the local side as a CANCEL LEM. When an HTTP client closes the response stream, the EMCPC creates the cancellation notification that the LEM carries. The local side cancels in the way its own transport requires.
- The EMCPC reads only what the transport rules require. The bridge rewrites no message, except to create a cancellation, to refuse, or to leave out a tool it does not support.

## What the minimum costs

- A local server cannot ask the client for anything.
- Two clients of one user can get an error when their ids collide. Small numbers are common ids, so this can happen often. Replacing ids in the proxy would remove it; it was not chosen, because the minimum changes no message.
- Tools that use mirrored parameter headers need an approval for each client and tool, and some can never be offered.
- A result that is not delivered in time is lost, and the request must be sent again. Keeping one is the job of the user's application.

Before MVP, each can be added when it is supported and justified.

## Open questions

None. What is not yet verified is listed in the MCP profile.

## The MCP profile (ruling 6)

The revision, the minimum features, the limits and **what has and has not been verified** live in one file, [`plugins/mcp/mcp-2026-07-28.json`](../../plugins/mcp/mcp-2026-07-28.json), with its [schema](../../plugins/mcp/schema/mcp-profile.schema.json). Code reads them from it and fixes none of them. That file, not this record, says which sources were not fetched or read only as a summary and which libraries are unchecked. At the time of this record its `conformance` is `unverified`.

- Like an engine plugin (ADR 0018), the profile is data that selects built-in behaviour. It cannot load code or name a host, and it cannot allow what a requirement denies: input requests, the tasks extension and a result cache can only be refused. `mirroredParameterHeaders` set to `by-signed-approval` allows nothing by itself; each use still needs its signed approval.
- A reader MUST refuse an unknown field, a value outside its range and an unknown revision, and MUST then not start serving MCP.
- While `conformance` is `unverified`, nothing may claim conformance with the revision, and each start logs a warning. `verified` is accepted only when the schema was read in full, the raw schema fetched and every library marked verified.
- A change to the file is a configuration change that is reviewed like code. The signed operator decisions are not kept in it.

The numbers in this record are the file's starting values. The file, within its schema's ranges, is what a deployment runs with.

## Consequences

- The protocol's MCP binding and specs 003, 004, 005, 008 and 010 are updated. The `.proto` file changes only in comments.
- **Outdated and not yet redone:** spec 005's plan, data model and tasks, its Node transport contract, the C# message classifier and its tests, the error action texts in the C# shared kernel, and the reference deployment's example.
- A local MCP server must also support this revision, and so must the engine adapter.
- No code reads the profile yet (spec 005, T005-017). Choosing and checking the libraries is T005-018.
- Test vectors are needed for the new mapping, with each refusal above and the accepted case next to it.
