# Feature spec: MCP binding and Local Client Event Poll

Feature: `005-mcp-binding` · Status: Draft · Milestone: M1 (stdio, proxy), M2 (Node in-process) · Owner: David · Created: 2026-11-25
Bounded contexts: Messaging, Endpoints, Channel · Protocol: [mcpbridge-protocol-v0.3](../../docs/protocol/mcpbridge-protocol-v0.3.md)

## Summary

To the EC the EMCPC is just an MCP server (stdio, Streamable HTTP or an in-process Node transport); to the local MCP server or engine the LC is just an MCP client. The binding follows MCP revision 2026-07-28, which has no MCP sessions; JSON-RPC passes through unchanged, and the bridge keeps one bridged session of its own for each caller and endpoint. The LC receives LEMs from the LMCPC over LCP, a single gRPC bidi stream over a local socket or a trusted LAN, secured by a Noise handshake. An operator enrols each LC's own key and its endpoints; Noise proves that key on every connection, and the LMCPC sets when the connection expires. An endpoint can also require a user, validated with OpenID Connect ([ADR 0027](../../docs/adr/0027-local-client-channel-authentication-and-user-validation.md)).

## Clarifications

### Session 2026-11-26

- **Superseded on 2026-12-01: revision 2026-07-28 has no batch.** Q: Is "each batch element mapped separately" the right behaviour for MCP batch requests? → A: Yes, confirmed — expected behaviour for a peer-to-peer bridged session: there is no batch-level LEM kind, each array element becomes its own independently mapped LEM per the message mapping table.
- **Superseded on 2026-12-01 (see below).** Q: What does local-token rotation actually look like? → A: Each rotation generates a new token from a secure random source, never derived or predictable. Rotation overlaps: the previous token stays valid for a TTL window so an in-flight LC can still retry with it, and the next round's token is already generated and ready before that TTL expires — the same overlap pattern as API key rotation (FR-001) and session tickets (003).

### Session 2026-12-01

- Q: May local clients keep a shared or stored token as an exception? → A: No exception. A key only identifies an already enabled client, what proves a session is made during that session, and authentication is checked then and sets how long the connection lives (FR-005-10, FR-005-14).
- Q: Which model? → A: A simplified form of OpenID, so that it can move to a major off-the-shelf provider (FR-005-19).
- Q: Do bearer tokens break the policy? → A: Not at the user identity level, where they only validate a user. Channel authentication stays separate (FR-005-15, FR-005-19, FR-005-20).
- Q: Approve a constitution change for local clients that prove a key over TLS? → A: There is no contradiction. OpenID is needed for user management, and Noise stays at the connector protocol level. The constitution is not changed ([ADR 0027](../../docs/adr/0027-local-client-channel-authentication-and-user-validation.md) records the reading).
- Q: Should the link between a local client and the connector use Noise too? → A: Yes (FR-005-09, FR-005-10). This replaces the first draft, which used TLS and a signed challenge.
- Q: Is it right that OpenID Connect handles user identity, and that the ID token travels inside the encrypted connection and cannot connect on its own or add permissions? → A: Yes. And an open connection coming from anywhere must not be trusted blindly, a connection from the same machine included (FR-005-09, FR-005-10, FR-005-15, FR-005-17, FR-005-20).
- Q: Another local program could use the EMCPC's HTTP listener to reach a remote endpoint. Is that an undefined area? → A: No. By transitivity the same rules apply. With user identity settled through OpenID Connect, the MCP side must let any LLM client or host use it with the proper check, or ask for its own when that is mandatory (FR-005-25 to FR-005-31, [ADR 0028](../../docs/adr/0028-mcp-side-uses-standard-mcp-authorization.md)).
- Q: Is a standard MCP client's access token enough as the calling program's proof? → A: Yes. This is what the project is solving: a back-to-back bridged MCP that connects sites over a secure interoperation channel.
- Q: What does "ask for their own if mandatory" mean? → A: Some LLM hosts and services enforce their own trusted OAuth connections, so they may need to manage the authentication (FR-005-28).
- Q: Are the token lifetime limits right (one hour at most by default, 5 minutes to 24 hours)? → A: Yes (FR-005-32).
- Q: Is it right that an invalid website origin is refused, and that a request with no origin still has to pass the token check? → A: Yes. A cross-origin (CORS) type check is needed for any connection from outside the local network (FR-005-30, FR-005-33).
- Q: No website is allowed until an operator adds it? → A: Right. The constitution is to be reviewed again: unmanaged connections are not allowed.
- Q: Exact addresses only, with no wildcard, pattern or null? → A: Yes. Null is nothing to connect (FR-005-33).
- Q: No cross-site browser cookies or other automatic credentials? → A: Correct. They can be tampered with by a man in the middle; the exposed surface must be reduced, not increased (FR-005-35).
- Q: Which MCP versions, given that revision 2026-07-28 removes sessions? → A: The earlier MCP assumptions were made without enforcing the rules and specifications of revision 2026-07-28. Any documentation and rules that do not match it are outdated ([ADR 0029](../../docs/adr/0029-mcp-binding-follows-revision-2026-07-28.md)).
- Q: Older MCP clients and servers would not connect. Does that matter? → A: Compatibility has no meaning here; the project is before MVP, where any supported and justified change is allowed (Constitution XV).
- Q: Accept ADR 0027? → A: Accepted.
- Q: May a local command-line or in-process connection be served without proving a user or caller? → A: Allowing it violates the constitution's principles. It is denied unless an operator gives signed approval for that endpoint (FR-005-31).
- Q: How much MCP support, and what about duplicate request ids? → A: Create the minimum by schema defaults ([ADR 0029](../../docs/adr/0029-mcp-binding-follows-revision-2026-07-28.md); FR-005-07, FR-005-43, FR-005-44).
- Q: How should `x-mcp-header` be treated? → A: Properly sanitized and stripped of sensitive information, as the standard states, and allowed only if a specific LLM needs it on its local client (FR-005-45, FR-005-46).
- Q: How should saved results be treated? → A: Short-lived. They must be returned to the base LLM context, or be asked for as a retrieval (RAG) document; that is not a stated feature, only the possible consequence (FR-005-47).
- Q: The raw MCP schema could not be fetched, parts of the schema page were read only as summaries and library support is unchecked. How should that be handled? → A: It must be recorded in a JSON configuration file, not hard-coded (FR-005-48).
- Q: Is this reading right: anything needed longer than delivery is obtained as a retrieval document from outside the bridge? And should result content stay out of long-term logs? → A: The reading is correct. Keep result content out of long-term logs; the user must provide a store location (FR-005-49; FR-007-04).
- Q: Approve the sentence that lets an approved transport with no listener serve a caller that proves nothing? → A: Agreed, but the user needs a warning about this condition (FR-005-31, FR-005-50).
- Q: Accept the header approval limits? → A: Yes; this needs to be handled by capability increments (FR-005-45).
- Q: Should optional payload logs also expire quickly? → A: Yes; there is no reason to keep them except that the user requires it. Default 29 days, configurable by the user (spec 007, FR-007-11).
- Q: Should content stay out of long-term logs, prompts included? → A: Yes; logs are diagnostic data (spec 007, FR-007-04).
- **Since the user saves results (see below), this is the task of the user's own application, not of the bridge.** Q: Who is responsible for a store location? → A: The user must indicate where and ensure proper accessibility and permissions; the recommendations on controlling the location are agreed (FR-005-49).
- **Since the user saves results (see below), this is the task of the user's own application, not of the bridge.** Q: What happens when saving fails? → A: An immediate warning to the user and the required log entry (FR-005-49).
- Q: Retrieval over saved results? → A: No retrieval service. Only on the user's side, with a location the user provides; otherwise sensitive data would be exposed in the bridge process (FR-005-49).
- **Superseded on who saves (see the next answer).** Q: Who saves results, and how long do waiting requests last? → A: Agreed: the external MCP service for external users and the local client for local users; waiting requests have their own limit and are erased when finished or expired (FR-005-49; spec 008, FR-008-25).
- Q: Who saves results? → A: The user: the user's own application, and no bridge component (FR-005-49).
- Q: How long may a request wait, and what does the 29-day default apply to? → A: From 5 seconds to 24 hours, 24 hours by default. A job record without content survives restarts for 29 days by default (spec 008, FR-008-25).
- Q: What is the longest period for optional payload logs? → A: 90 days (spec 007, FR-007-11).
- Q: Accept ADR 0028 and ADR 0029? → A: Both accepted.
- Q: Approve the new Constitution II wording? → A: Yes (constitution 2.9.0).
- Q: Does a granted user with a token from an allowed authorization server make a connection managed, without enrolling each client program? → A: Yes. This is why a particular LLM provider needs to be handled as a plugin, or tailored MCP host (FR-005-39).
- Q: Must adding websites or identity providers be a signed admin decision? → A: Yes, editable in the management UI, as pending work (FR-005-38; spec 006, FR-006-12).
- Q: May a hosting company's proxy see access tokens? → A: Yes, after an explicit operator choice with the exposure documented (FR-005-30).

## User stories

### US1 - EC uses a remote local MCP server over stdio (P1)

A desktop agent adds the EMCPC as an MCP server entry and calls tools on a home MCP server.

**Independent test:** Configure a desktop MCP client with the EMCPC stdio command and list tools from the home server.

**Acceptance scenarios**

1. Given an MCP client config entry launching the EMCPC with an endpoint alias, when the client sends its first request, such as `server/discover`, then a bridged session opens and the local side answers.
2. Given a request, when it is sent, then it becomes a REQUEST LEM with a new `message_id` and the MCP `id` untouched inside the payload.

### US2 - Site uses the in-process Node transport (P1)

A Node site imports `BridgeClientTransport` and uses the standard MCP `Client` with no extra process.

**Independent test:** Run the sample site (shared-hosting setup) against a local LMCPC and an echo MCP server.

**Acceptance scenarios**

1. Given `new Client(...).connect(new BridgeClientTransport({ endpoint }))`, when `callTool` runs, then the result arrives with progress notifications as STREAM_DELTA.
2. Given an aborted signal, when it fires, then the request is cancelled with a CANCEL LEM and the LC aborts the call.

### US3 - LC receives LEMs over LCP (P1)

An enrolled LC, on the same machine or on a trusted LAN, proves its own key and subscribes to its endpoints.

**Independent test:** Enrol an MCP-proxy LC, connect it over a local socket and over a LAN, and check that an unknown key, a replayed handshake message and an endpoint outside the enrolment are refused and rate limited.

**Acceptance scenarios**

1. Given an enrolled LC, when its handshake proves its key, then it receives the session expiry and its endpoints, and events flow in both directions on the same stream.
2. Given an unfinished handshake, when anything but a handshake message is sent, or the time to answer passes, then the stream closes and no event is delivered.
3. Given handshake messages recorded from one connection, when they are sent on another, then they are refused.
4. Given an LC enrolled for one endpoint, when it asks for two, then the whole authentication is refused.
5. Given a reconnecting LC with `resume_cursor`, when it has authenticated, then its own undelivered events for granted endpoints are replayed.
6. Given an LC on an untrusted network path, or one that finds a different LMCPC key, then no session is made, and in the second case the LC does not reveal its identity.
7. Given a connection that reaches its expiry, then it closes. Given a new stream made before that, then it takes over, and no event or reply is lost.
8. Given a revoked client key, then its open connections close at once.

### US4 - Requests for input are refused (P2)

A local server cannot ask the external client for input.

**Independent test:** Make the local server answer a tool call with a request for sampling and check it is refused.

**Acceptance scenarios**

1. Given a result that asks for input, when it reaches the connector side, then the external client gets an error in its place and the user is not asked, whatever the client declared.

### US5 - Endpoint discovery (P2)

An EMCPC lists only the endpoints it is allowed to reach, as opaque aliases with labels.

**Independent test:** Register two endpoints with different `allowed_clients` and list from two clients.

**Acceptance scenarios**

1. Given `ListEndpoints`, then only endpoints whose `allowed_clients` include the caller are returned.

## Edge cases

- A JSON-RPC batch (JSON array) is refused.
- An HTTP client closes a request's response stream: the request is cancelled.
- A request of an older MCP revision, `initialize` included, is refused with the supported versions named.
- A bridged session with no request in progress closes after the idle time.
- LC disconnects mid-request: LMCPC returns an MCP error for in-flight requests after `reassembly_timeout_ms`.
- Very large LC payloads: streamed to the LC in chunks (`LcpEvent.chunk_index`), not reassembled in memory.
- A device with no correct clock authenticates: the handshake needs no clock, and the LMCPC sets the expiry.
- A connection expires while a request is in progress: the LC's new stream takes over, and the reply is accepted there.
- An event is larger than one Noise message: the LMCPC splits it into chunks that fit.
- Many failures that name one client come from one source: that source is limited, and the real client can still connect.
- The user's provider cannot be reached and no usable key is cached: endpoints that require a user are refused, and others still work.
- A resume cursor of another client, or of another user, replays nothing.
- A connector with no identity provider configured: client authentication works, and no endpoint can require a user.

## Functional requirements

| Id | Requirement |
|---|---|
| FR-005-01 | The EMCPC MUST offer stdio and Streamable HTTP bindings, and in Node an in-process MCP TypeScript SDK `Transport`. |
| FR-005-02 | MCP sessions MUST NOT be assumed. The EMCPC MUST keep at most one bridged session for each caller and endpoint, where the caller is the validated user or, without one, the local stdio or in-process caller. It MUST open on a request, MUST carry independent requests, MUST NOT be shared between users, and MUST close after the idle time (default 300 s, 30 to 3 600), on removal of access or on channel failure. A connection or process MUST NOT be treated as a conversation. |
| FR-005-03 | The EMCPC MUST read only what the MCP transport rules and the message mapping require, and MUST NOT rewrite a message, except to create a cancellation or to refuse. |
| FR-005-04 | MCP messages MUST map to LEM kinds per the mapping table (REQUEST, RESPONSE with `correlation_id` and `request_crc32c`, NOTIFICATION, STREAM_DELTA for progress, CANCEL for cancelled). |
| FR-005-05 | On CANCEL the LC MUST abort the running engine or server call and send no result. |
| FR-005-06 | The bridge MUST serve MCP revision 2026-07-28. Per-request protocol data and `server/discover` MUST pass through unchanged to the local side. A request of an older revision, `initialize` included, MUST be refused with the unsupported version error that names the supported versions. |
| FR-005-07 | No kind of input request MUST be allowed. The connector side MUST refuse every result that asks the external client for input, with an error in its place, whatever the client declared, and MUST refuse a request that carries input responses or request state. |
| FR-005-08 | `ListEndpoints` MUST return only endpoints whose `allowed_clients` include the caller, as aliases plus display labels. |
| FR-005-09 | LCP MUST be one gRPC bidi `Subscribe` stream over a Unix socket or named pipe (same host) or over TCP on loopback or a trusted LAN, secured on every path by `Noise_XX_25519_ChaChaPoly_SHA256` inside the stream, with a prologue that names LCP and the intended LMCPC. The LC MUST verify the LMCPC's pinned static key before it reveals its own identity. The TCP listener MUST be off by default. TLS, file and pipe permissions MUST NOT count as identity. Otherwise the LC MUST be refused. |
| FR-005-10 | The LC MUST be identified by its enrolled static key, which the Noise handshake proves. `LcpHello` MUST travel encrypted in the third handshake message and MUST carry no channel credential. No event may flow before the LMCPC has sent the session. The LMCPC MUST change no enrolment, grant or session before the handshake proves the key, MUST answer every refusal alike, and MUST limit failures by source. Failures MUST NOT lock a client out for other sources. |
| FR-005-11 | The LC MUST check `payload_crc32c`; `LcpAck` MUST echo it. |
| FR-005-12 | LCs MUST support `resume_cursor` replay of undelivered events, kept no longer than FR-005-47 allows. |
| FR-005-13 | Each LEM MUST carry exactly one JSON-RPC message. A batch MUST be refused. |
| FR-005-14 | The LMCPC alone MUST set each connection's expiry at authentication and tell the LC. It MUST NOT be later than the LMCPC's configured maximum, the end of the key's validity or, when a user is validated, the end of the user token. The LC MAY only ask for less. The connection MUST close at expiry. To continue, the LC MUST open a new stream with a new handshake, which takes over from the older one. For the same user, or where no user is required, no event or reply may be lost; work of one user MUST NOT move to a stream of another. No credential may be issued for use on another connection. |
| FR-005-15 | Bearer and shared-secret credentials MUST NOT authenticate an LCP channel. A bearer token MUST NOT open a connection, replace the handshake of FR-005-10 or add a permission. |
| FR-005-16 | An LC MUST make its own static key pair and keep the private key. Only an operator with the Admin role MUST be able to enrol its public key, by a signed decision, with allowed endpoints and an end of validity. There MUST be no self-enrolment over the network. A client MAY have two valid keys at once. The LMCPC MUST store public keys only and MUST refuse a low-order key. |
| FR-005-17 | LC access MUST be denied by default. A request for an endpoint outside the enrolment MUST refuse the whole authentication. Every later message MUST be checked against the granted endpoints. A resume MUST replay only events of the same client and a granted endpoint, and of the same user where a user is required. |
| FR-005-18 | Revoking a key or client, or removing an endpoint or user permission, MUST close the affected connections at once. |
| FR-005-19 | On LCP, an endpoint MAY require a user, validated with an OpenID Connect ID token. The token MUST be read only after the handshake has proven the client's key. Providers MUST come only from the LMCPC's managed list. Issuer, audience, signature and expiry MUST be checked, and unsigned or shared-secret signatures MUST be refused. |
| FR-005-20 | For an endpoint that requires a user, both the client and the user MUST be allowed. A user's access MUST be granted by a signed operator decision, and MUST only narrow what the client may do. |
| FR-005-21 | A user token MUST NOT be stored, logged or sent onward. |
| FR-005-22 | Provider keys MUST be fetched only over HTTPS from the configured issuer, with no redirects and with size and time limits, and refetches caused by unknown key names MUST be rate limited. Without a usable key, the user check MUST fail. This applies to LCP and to the MCP side. |
| FR-005-23 | Before authentication, the LMCPC MUST bound the size of each message before parsing it, the time to answer and the number of connections that wait. These settings MUST NOT be negotiated. |
| FR-005-24 | Each sealed LCP message MUST fit in one Noise message. The LMCPC MUST close a stream before it carries 2^20 messages or 1 GiB in either direction. |

Requirements for the MCP side, where the external client connects ([ADR 0028](../../docs/adr/0028-mcp-side-uses-standard-mcp-authorization.md)):

| Id | Requirement |
|---|---|
| FR-005-25 | On Streamable HTTP, every request MUST be authorized, from the same machine too. An open connection, a session id or an origin MUST NOT admit a request. The only exceptions are a cross-origin preflight, which MUST do nothing, and reading the protected resource metadata, which MUST hold only what sign-in needs. |
| FR-005-26 | The EMCPC MUST follow the MCP authorization specification as a protected resource, so that a client that follows it connects with no custom code: it MUST publish protected resource metadata, challenge a request that has no valid token, report a missing permission, and take the token only from the authorization header. |
| FR-005-27 | The EMCPC MUST accept only an access token from an authorization server on its managed list, with a valid signature in a configured asymmetric algorithm, a valid issuer, expiry and scope, issued for this MCP endpoint. It MUST refuse unsigned and shared-secret signatures, tokens without an issue time or an expiry, ID tokens and tokens for other services. |
| FR-005-28 | A host MUST be able to manage the whole sign-in itself: client registration, user sign-in, and keeping and refreshing tokens. The EMCPC MUST NOT require any step, header or credential beyond MCP authorization, MUST NOT issue or share a credential for MCP clients, and MUST NOT hold a host's client secret or refresh token. Its metadata MUST name the resource exactly as users enter the address and MUST list the intended authorization server first. |
| FR-005-29 | A user MUST reach only endpoints that an operator granted to that user and that the EMCPC's own identity may reach. A user token MUST NOT open, change or replace the connector channel, and, as FR-005-21 says, MUST NOT be stored, logged or sent onward, including across the bridge. |
| FR-005-30 | The EMCPC MUST refuse an HTTP request that carries an invalid origin. A request with no origin MUST still be authorized. It MUST listen on loopback by default. Any other address MUST be off by default. A listener reached from outside the machine, as a hosted service needs, MUST be HTTPS, ended by the EMCPC, the operator's front proxy on the same host or the hosting platform's front proxy. The last MUST be an explicit, signed operator choice with the exposure documented. A host's network addresses or client certificate MAY narrow access and MUST NOT count as identity. |
| FR-005-31 | Over stdio and the in-process transport, access MUST be denied by default. A request MUST be refused unless it carries a user token, checked as in FR-005-27 and FR-005-29, or an operator has given signed approval for that endpoint to serve a local caller that proves nothing. An approval MUST cover one endpoint, MUST take effect and be withdrawn at once, and MUST NOT apply to Streamable HTTP or LCP. Over stdio the token comes from the environment or from the EMCPC's own sign-in. |
| FR-005-32 | The EMCPC MUST refuse an access token whose lifetime is longer than its configured maximum: 3 600 s by default, set from 300 to 86 400 s. |
| FR-005-33 | A cross-origin check MUST apply to every connection from outside the local network, and, so that this never depends on judging where a request came from, on every HTTP listener. Allowed origins MUST be an exact managed list of the EMCPC, empty by default, with no wildcard, pattern or null origin. A request whose origin is null MUST be refused. A preflight from a listed origin MUST be answered without a token and MUST do nothing else. A response to a listed origin MUST name that origin only, MUST let the client read the authorization challenge and MUST NOT allow browser credentials. |
| FR-005-34 | A response or stream opened by a request MUST end no later than the expiry of that request's token, and at once when the user's grant is removed. |
| FR-005-35 | The EMCPC MUST NOT set cookies and MUST NOT accept a cookie or any other automatic browser credential as proof. |
| FR-005-36 | A bridged session, and any handle of the bridge that a client sends back, MUST be bound to the user that created it. A request from another user MUST be refused. Before a token has passed, the listener MUST bound message sizes before parsing and MUST limit failures by source. |

Requirements added on 2026-12-01 for managed connections and MCP revision 2026-07-28:

| Id | Requirement |
|---|---|
| FR-005-37 | Every incoming connection MUST be managed and denied by default. On the MCP HTTP side that means an authorization server on the managed list, a user that an operator granted and, for a browser, a listed origin. The client program is not enrolled one by one. |
| FR-005-38 | Adding, changing or removing an authorization server or identity provider, an allowed origin, a user grant, a local client, an approval for an unproven local caller, a mirrored header approval or the hosting proxy choice MUST be a signed decision through the Admin interface (spec 006, FR-006-12). |
| FR-005-39 | A need of one MCP host or LLM provider MUST be met by a host profile: data that selects built-in behaviour. A profile MUST NOT load code, weaken a check or admit an unmanaged connection, and MUST NOT by itself add an origin or an authorization server. |
| FR-005-40 | On Streamable HTTP, the EMCPC MUST take POST only, answer GET and DELETE with 405, and refuse a request whose protocol, method, name or mirrored parameter headers do not match its body. The MCP proxy MUST set those headers when it calls a local server over HTTP. |
| FR-005-41 | A request MUST be cancelled when its HTTP response stream closes, or on the cancellation notification over stdio. The local side MUST cancel as its own transport requires. |
| FR-005-42 | Every result and every notification that belongs to a request MUST carry that request's message id, so that it returns on the right response. |
| FR-005-43 | The MCP proxy MUST NOT change a request id or progress token. It MUST answer with an error a request whose id or progress token matches one still unanswered towards the same local server. |
| FR-005-44 | The bridge MUST add no MCP capability. A result MUST be accepted only as complete; a missing, unknown or other type MUST be refused. The tasks extension MUST NOT be supported. The bridge MUST cache no result. |
| FR-005-45 | Mirrored parameter headers MUST be denied by default and allowed only when a specific LLM needs them on its local client, by a signed operator decision for that client, endpoint, tool and each parameter. A host profile alone MUST NOT allow them. Each approval is one capability increment: capabilities are added one at a time, each named, justified, tested and able to be withdrawn, and none grows by itself. A tool that is not approved, or whose definition differs from its approval, MUST be left out of the tool list and calls to it refused, with a logged warning. A list with tools left out MUST be marked as private to the caller. |
| FR-005-46 | A sensitive value MUST NOT be mirrored into a header; a tool with a sensitive marked parameter MUST NOT be offered, whatever its approval. Header names, parameter types and places, values and their encoding MUST be checked as the MCP specification says, lengths MUST be bounded, no inbound header MUST be copied onward, and mirrored values MUST NOT be logged. |
| FR-005-47 | A saved copy of a result MUST exist only to return it to the caller that asked. It MUST be short-lived, MUST be erased once delivery is acknowledged, MUST be returned only while that caller has access, and MUST NOT be reused for another request or indexed for retrieval. The bridge MUST NOT offer retrieval of saved results. |
| FR-005-48 | The MCP revision, the minimum features, their limits, the sources not fetched or read only in part, and each library's checked state MUST be held in a JSON profile file, not fixed in code. The profile MUST select built-in behaviour only: it MUST NOT allow what a requirement denies, load code or name a host. An unknown field, a value outside its range or an unknown revision MUST be refused, and MCP MUST NOT then be served. While the profile says it is unverified, conformance MUST NOT be claimed and each start MUST log a warning. |
| FR-005-49 | Result content MUST NOT enter any node's logs or long-term storage, even with redacted payload logging on. No bridge component MUST keep a result beyond the delivery copies of FR-005-47, or write one to a user's storage. Saving a result is done by the user's own application; the user chooses where and is responsible for its accessibility and permissions. Documents for users MUST say so, and MUST advise that the location comes only from the application's own settings, that users' results stay apart, and that a failed save warns the user at once and is logged without content. Nothing in the bridge may read saved results, index them or serve from them. |
| FR-005-50 | Where an approval lets a local caller that proves nothing use an endpoint, the user MUST be warned: before the approval is signed, naming the endpoint and saying that whatever starts the process can use it without proving anything; at every start while an approval is active; and wherever approvals are listed. The warning MUST NOT be preselected as accepted or turned off, MUST NOT be written to the protocol output of stdio, and the audit entry MUST say that it was shown. |

## Key entities

- **LemEnvelope:** kind, message id, correlation id, CRCs, content type, created at, ttl.
- **Endpoint:** id (private to LMCPC), alias, display label, kind (mcp-proxy, llm-engine), allowed clients, allowed kinds of input request.
- **LcSubscription:** lc id, endpoint ids, cursor.
- **LocalClientEnrolment:** client id, name, static public keys with validity and revocation, allowed endpoints, the operator's signed decision.
- **LocalClientSession:** one authenticated connection: client id, key id, user (when validated), granted endpoints, expiry.
- **IdentityProvider:** issuer, expected audience, allowed algorithms; part of the LMCPC's own configuration.
- **LocalUserAccess:** a user (issuer and subject) and the endpoints an operator granted.

## Success criteria

| Id | Measure |
|---|---|
| SC-005-01 | An unmodified MCP client (stdio) lists and calls tools on a home MCP server through the bridge. |
| SC-005-02 | JSON-RPC bytes received by the local server equal the bytes sent by the EC (byte-for-byte test). |
| SC-005-03 | Cancel reaches the engine within 200 ms on a LAN. |
| SC-005-04 | In tests, 100% of replayed, wrong-server-key, wrong-client-key, expired-enrolment and wrong-endpoint attempts are refused, and 0 events are delivered before authentication. |
| SC-005-05 | A revoked client's open connections close within 1 s. [ASSUMPTION] |
| SC-005-06 | 0 private keys, shared secrets or user tokens are found in the connector's storage or logs. |
| SC-005-07 | On the MCP HTTP listener, apart from the two exceptions of FR-005-25, 100% of requests with no token, an expired token, an ID token, a token for another service or an invalid origin are refused. |
| SC-005-08 | At least two unmodified MCP clients that follow MCP authorization connect with no custom code. [ASSUMPTION] on the number. |
| SC-005-09 | In tests, 100% of requests and preflights from unlisted origins are refused, and 0 preflights reach MCP processing. |
| SC-005-10 | In tests, 0 responses stay open after their token expires, and 100% of attempts to use another user's session or handle are refused. |
| SC-005-11 | In tests with redacted payload logging on, 0 bytes of result content are found in log files or the database, and 0 results remain in any bridge component once their delivery copies expire. |
| SC-005-12 | In tests, 100% of hosts with an active approval show the warning at start, 0 approvals can be signed without it, and 0 warning bytes appear on the stdio protocol output. |

## Open questions about local client authentication (2026-12-01)

- Settled on 2026-12-01: the owner accepted [ADR 0027](../../docs/adr/0027-local-client-channel-authentication-and-user-validation.md), its limits included.
- [ASSUMPTION] A revoked client's open connections close within 1 s (SC-005-05). The record says "at once" and gives no time.
- No identity provider has been tried.
- Enrolment and user grants depend on signed audit entries and multi-factor sign-in, which are not built (spec 006).

## Open questions about the MCP side (2026-12-01)

Settled on 2026-12-01: the owner accepted ADR 0028 and ADR 0029. These remain:

- Does the owner's ruling that hosts may need to manage the authentication also cover a local MCP server that requires its own authorization from the MCP proxy?
- The management of the lists in FR-005-38 is pending work (spec 006). Nothing that depends on it can ship before it exists.
- The format and the checks of a host profile (FR-005-39) are not designed yet.
- No host or provider has been tried. Which must be tried first?
- What is not yet verified, MCP library support included, is listed in the MCP profile, `plugins/mcp/mcp-2026-07-28.json`.

## Open questions about local clients on other devices (2026-11-30)

- [NEEDS CLARIFICATION] The owner needs IPv6 for local IoT cases, where a client runs on a small single-board computer. When that computer is a separate device, the local client connects over the trusted local network, authenticated by Noise (ADR 0027). Must that listener accept IPv6, and which address types? Some small networks have only link-local IPv6 addresses; no rule says yet whether the listener accepts them. (Engine connections are a different path: they refuse link-local unless a connection opts in, ADR 0017.)

## Normative source (protocol v0.3, verbatim)

> Copied from `docs/protocol/mcpbridge-protocol-v0.3.md`. If they differ, the protocol doc wins and this copy must be refreshed.

### MCP binding

To the EC, the EMCPC is just an MCP server; to the local MCP server or engine, the LC is just an MCP client. MCP JSON-RPC passes through unchanged. The binding follows MCP revision 2026-07-28, which has no protocol sessions and no `initialize` handshake ([ADR 0029](../../docs/adr/0029-mcp-binding-follows-revision-2026-07-28.md)).

#### External side: how the EC connects

- **stdio:** the EC launches the EMCPC as a local MCP server process (the usual MCP client config entry), with the endpoint alias as an argument.
- **Streamable HTTP:** the EMCPC listens on localhost and serves MCP Streamable HTTP: one endpoint that takes POST. GET and DELETE get 405, there is no stream resumption, and `Mcp-Session-Id` and `Last-Event-ID` are ignored.
- **Authorization on Streamable HTTP** (decided by [ADR 0028](../../docs/adr/0028-mcp-side-uses-standard-mcp-authorization.md); not built yet): no open connection is trusted, from the same machine too. Authorization is REQUIRED, as the MCP authorization specification (revision 2026-07-28) describes it, so that any MCP client that follows it can connect.
  - The EMCPC is an OAuth 2.1 resource server. It MUST publish protected resource metadata (RFC 9728), answer 401 with a `WWW-Authenticate` challenge when no valid token is given, and 403 `insufficient_scope` when a permission is missing.
  - Every request MUST carry the access token in the `Authorization: Bearer` header, never in the address. A connection, session id or origin admits nothing. The only exceptions are a cross-origin preflight, which MUST do nothing, and reading the protected resource metadata, which a client needs before it has a token and which MUST hold only what sign-in needs.
  - Authorization servers come only from the EMCPC's managed list and are found by OpenID Connect discovery or RFC 8414. The EMCPC MUST check signature, issuer, expiry, scope and that the token was issued for this MCP endpoint. It MUST refuse ID tokens and tokens for other services.
  - A host MAY manage the whole sign-in: client registration, user sign-in and tokens. The EMCPC MUST NOT require anything beyond MCP authorization, issue or share a credential, or hold a host's client secret or refresh token. Its metadata MUST name the resource exactly as users enter the address, and list the intended authorization server first.
  - Only configured asymmetric algorithms are accepted; unsigned and shared-secret (HMAC) tokens, and tokens without `iat` or `exp`, MUST be refused. A response or stream opened by a request MUST end no later than the token's expiry, and at once when the user's grant is removed. A bridged session, and any handle of the bridge that a client sends back, MUST be bound to the issuer and subject that created it. Before a token has passed, the listener MUST bound sizes before parsing, rate limit failures by source and rate limit key fetches caused by unknown key names. The EMCPC MUST NOT set cookies or accept them as proof.
  - The access token is the calling program's proof on the MCP side. The EMCPC MUST refuse a token whose lifetime is longer than `mcp_max_token_lifetime_seconds` (default 3 600, range 300 – 86 400).
  - A user reaches only endpoints that an operator granted to that user and that the EMCPC's own identity may reach. The token never opens or changes the connector channel, and MUST NOT be stored, logged, sent across the bridge or passed on.
  - The EMCPC MUST validate `Origin` when a request carries one and answer 403 to an invalid one. A request with no `Origin` still needs a token.
  - A cross-origin (CORS) check MUST apply on every HTTP listener, which covers every connection from outside the local network without judging where a request came from. Allowed origins are an exact managed list of the EMCPC, empty by default, with no wildcard, pattern or `null`; a request whose origin is `null` MUST be refused. A preflight from a listed origin is answered without a token. The response MUST name that exact origin, MUST let the client read `WWW-Authenticate`, and MUST NOT allow browser credentials. The protected resource metadata follows the same list. The check does not stop a program that is not a browser; the token does.
  - The EMCPC listens on loopback by default; any other address is off by default. A listener reached from outside the machine, which a hosted service needs, MUST be HTTPS, ended by the EMCPC, by the operator's front proxy on the same host, or by the hosting platform's front proxy. The last MUST be an explicit, signed operator choice with the exposure documented, because that proxy sees tokens and MCP messages in the clear. A host's network addresses or client certificate MAY narrow access and are never identity.
  - Adding, changing or removing an authorization server, an allowed origin, a user grant or the hosting proxy choice MUST be a signed decision through the Admin interface.
  - A need of one MCP host or provider is met by a host profile: data that selects built-in behaviour. It MUST NOT load code, weaken a check or admit an unmanaged connection.
- **stdio and in-process:** stdio has no listener and takes credentials from its environment, as the MCP specification says. Denied by default: a stdio or in-process request MUST be refused unless it carries a user token, checked in the same way, or an operator has given signed approval for that endpoint to serve a local caller that proves nothing. Such an approval never applies to Streamable HTTP or LCP (ADR 0028). The user MUST be warned about this condition: before the approval is signed, naming the endpoint and saying that whatever starts the process can use it without proving anything; at every start while an approval is active; and wherever approvals are listed. The warning MUST NOT be preselected as accepted or turned off, MUST NOT be written to the protocol output of stdio, and the audit entry MUST say that it was shown.
- The EMCPC MUST read only what the MCP transport rules and the mapping below require: the JSON-RPC `id` and `method`, the name or address in `params`, the protocol fields in `_meta` and the parameters that headers mirror. It MUST NOT rewrite a message, except to create a cancellation or to refuse.
- On Streamable HTTP, the EMCPC MUST check `MCP-Protocol-Version`, `Mcp-Method`, `Mcp-Name` and every mirrored parameter header against the body, and refuse a mismatch as the MCP specification says. The MCP proxy MUST set them when it calls a local server over HTTP.
- A request of an older MCP revision, `initialize` included, MUST be refused with the unsupported version error, which names the supported versions.

- **In-process library (Node):** a site or service imports the EMCPC as a module that implements the MCP TypeScript SDK's client `Transport` interface, so application code uses the standard MCP `Client` with no extra process. This is the binding for Node-only hosts such as a site on shared hosting (see the reference deployment, `docs/reference/host-llm-engine-client.md`).

#### Local side: two kinds of LC

| LC kind | Talks to | What it does |
|---|---|---|
| MCP proxy | A local MCP server over stdio or Streamable HTTP, of the same MCP revision | Forwards JSON-RPC unchanged in both directions |
| Engine adapter | A privately hosted LLM engine, through its native or OpenAI-compatible HTTP API | Exposes the engine as MCP tools (for example `chat`, `generate`, `list_models`) and translates calls to the engine's HTTP API |

#### Message mapping

Each LEM carries one JSON-RPC message. A batch MUST be refused.

| MCP message | LEM kind | Notes |
|---|---|---|
| Request (has `id` and `method`) | REQUEST | `message_id` new; MCP `id` stays inside the payload |
| Result or error, a result that asks for input included | RESPONSE | `correlation_id` = the request's `message_id`; carries `request_crc32c` |
| `notifications/progress` | STREAM_DELTA | Sent only when the request asked for progress. `correlation_id` = the request's `message_id`. Engine adapters send partial text this way |
| Any other notification | NOTIFICATION | One that belongs to a request, `subscriptions/listen` included, carries its `message_id` as `correlation_id` |
| Cancellation | CANCEL | The LC MUST abort the running engine or server call and send no result |

On Streamable HTTP, closing a request's response stream cancels it, and the EMCPC creates the cancellation notification that the CANCEL LEM carries. On stdio, `notifications/cancelled` cancels. The local side cancels as its own transport requires.

#### Bridged sessions and requests (ADR 0029)

- MCP has no session here, and an open connection or a process MUST NOT be treated as a conversation. A bridged session is the bridge's own encrypted channel and holds no MCP state. State across requests travels as handles inside the messages, unchanged.
- The EMCPC keeps at most one bridged session for each caller and endpoint. The caller is the validated user (issuer and subject), or, where no user is validated, the local process that uses stdio or the in-process transport. A bridged session MUST NOT be shared between users.
- The first request opens it, and it carries many independent requests. It closes with `CloseSession` after `mcp_bridged_session_idle_seconds` (default 300, range 30 – 3 600) with no request in progress, when the caller's access is removed, or when the channel fails.
- A token's expiry ends and cancels that request's response, not the bridged session.
- `server/discover` passes through to the local side. A result cached for one caller MUST NOT be used for another.

#### Minimum MCP support ([ADR 0029](../../docs/adr/0029-mcp-binding-follows-revision-2026-07-28.md))

The MCP revision, these features, their limits and what has been verified MUST come from the MCP profile, a JSON file (`plugins/mcp/`), and MUST NOT be fixed in code. The profile selects built-in behaviour only: it MUST NOT allow what this section refuses, load code or name a host, and an unknown field or a value outside its range MUST be refused. While its `conformance` is `unverified`, conformance with the revision MUST NOT be claimed.

The bridge adds no MCP capability of its own. `server/discover`, tools and other ordinary requests, progress, and `subscriptions/listen` (as an ordinary long request that ends with its token) pass through.

- A result MUST be accepted only as `complete`. A missing, unknown or other result type MUST be refused with an error in its place. The tasks extension is not supported.
- Towards a local server the MCP proxy is the sender. It MUST NOT change an id. It MUST answer with an error a request whose id or progress token matches one still unanswered.
- Mirrored parameter headers (`x-mcp-header`) are denied by default. They MUST be allowed only when a specific LLM needs them on its local client, by a signed operator decision for that client, endpoint, tool and parameter. Otherwise the connector side MUST leave the tool out of the list, refuse calls to it and log a warning. A list with tools left out MUST be marked `cacheScope` `private`. This does not meet, for unapproved tools, the MCP rule that an HTTP client supports these headers.
- A sensitive value MUST NOT be mirrored: a tool with a sensitive marked parameter MUST NOT be offered, whatever its approval. Names, types, values and encoding MUST be checked as the MCP specification says, lengths MUST be bounded, no inbound header MUST be copied onward, and mirrored values MUST NOT be logged.
- The bridge MUST cache no result. A copy kept only to deliver a result MUST be short-lived (`resume_window_seconds` for resending, otherwise `result_retention_seconds`, default 300, range 0 – 3 600), erased once delivery is acknowledged, returned only to the same caller while it has access, and never reused or indexed. The bridge offers no retrieval of saved results.
- Result content MUST NOT enter a node's logs or long-term storage, even with redacted payload logging on. No bridge component keeps a result beyond delivery or writes one to a user's storage. Saving a result is the task of the user's own application: the user chooses where and is responsible for its accessibility and permissions. Nothing in the bridge may read saved results, index them or serve from them; retrieval is possible only on the user's side.

#### Input requests

An MCP server sends no requests. It asks for input (sampling, roots or elicitation) inside a result. In the minimum, no kind of input is allowed: the connector side MUST refuse every such result with an error in its place, whatever the client declared, and MUST refuse a request that carries input responses or `requestState`.

#### Endpoint discovery

An EMCPC sends `ListEndpoints` on its control call; the bridge returns only endpoints whose `allowed_clients` include it, as opaque aliases plus a display label the LMCPC chose.


#### Local Client Event Poll (LCP)

- One gRPC bidirectional stream, `Subscribe`, replaces the earlier poll, subscribe and send calls: events flow down to the LC and replies and LC-initiated events flow up on the same stream.
- Transport is a Unix domain socket or Windows named pipe where LC and LMCPC share a machine (file permissions limit who connects, as an extra control and never as identity), otherwise TCP on loopback or a trusted LAN, with the listener off by default. Every LCP connection runs Noise XX inside the stream; TLS MAY run underneath as plumbing only. Both .NET and Node gRPC support Unix sockets.
- The LC authenticates as Local client authentication says. `LcpHello` travels encrypted in Noise message 3 and carries no channel credential. LMCPC MUST NOT send or accept an event before it has sent `LcpSession`.
- LMCPC decrypts and reassembles before this hop, which is accepted only from an LC that is authenticated as below, on the same host over a Unix socket or named pipe, or on a trusted LAN. Otherwise LMCPC refuses the LC. The LC then sees plain MCP JSON-RPC and checks `payload_crc32c`; `LcpAck` echoes it back.
- A reconnecting LC sends `resume_cursor` and, once authenticated, gets undelivered events replayed.
- An LLM adapter LC translates events to the engine's API (its native chat API, or an OpenAI-compatible `/v1/chat/completions`) and streams tokens back as `LEM_KIND_STREAM_DELTA`. It may call only engine URLs from its own config (SSRF guard). The engine address MUST be loopback or private network unless the operator opts that connection in to other addresses (off by default); cloud-metadata addresses MUST always be refused. Unencrypted HTTP MUST NOT leave the local network outside a development environment. The address MUST be checked when the connection opens, and redirects MUST NOT be followed. Compatibility with each client comes from an engine plugin selected by that connection.

#### Local client authentication

> Decided by [ADR 0027](../../docs/adr/0027-local-client-channel-authentication-and-user-validation.md). It is not built yet. Enrolment and user grants MUST NOT ship before signed audit entries and sign-in with a second factor exist.

Two layers are kept apart. **Channel authentication** is always required, is proven by Noise, and says which enrolled client is on the connection. **User validation** is optional and says which person uses it. Bearer and shared-secret credentials MUST NOT authenticate a channel. A bearer user token MUST NOT open a connection, replace channel authentication or add a permission. A local client is not a node: it has no certificate and needs no IP approval.

##### Enrolment

- The LC MUST make its own X25519 static key pair. The private key never leaves it.
- An operator with the Admin role enrols the public key through the Admin interface, after comparing its fingerprint (SHA-256 of the 32 raw bytes) outside the request, and sets the client id, the allowed endpoints and the end of validity (at most 365 days). The decision is signed. There is no self-enrolment over the network.
- A client MAY have two valid keys at once. LMCPC stores public keys only, MUST refuse a low-order key, and keeps its own LCP static private key, used only for LCP, in the secret store.
- The LC receives its client id, the audience (`urn:mcpbridge:lcp:<deployment>:<node>`), the address and the LMCPC's LCP static public key. None is secret; all MUST arrive unchanged.

##### Handshake

- The LC and LMCPC MUST run `Noise_XX_25519_ChaChaPoly_SHA256` in the `Subscribe` stream, with the LC as initiator. The prologue MUST be `mcpbridge/v1/lcp`, one zero byte, then the audience.
- No identity signature is used: Noise XX proves that each side holds its static private key.

| Step | From | Noise message | Payload |
|---|---|---|---|
| 1 | LC | XX message 1 | MUST be empty |
| 2 | LMCPC | XX message 2 | Empty. The LC MUST compare the LMCPC's static key with its pin and MUST stop if they differ, before it sends message 3 |
| 3 | LC | XX message 3 | `LcpHello` |
| 4 | LMCPC | Transport message | `LcpSession` |

- After the handshake, each `sealed` field is one Noise transport message holding an `LcpClientMessage` or an `LcpServerMessage`. It MUST NOT exceed 65 535 bytes, so each side splits what it sends to fit. A message that does not decrypt MUST close the stream.
- LMCPC MUST check message sizes before parsing, then that message 3 passes the handshake, then that the client's static key is enrolled, valid and not revoked, that `lc_id` matches that enrolment, the protocol version, the endpoints and the user token. Before message 3 passes it MUST NOT change any enrolment, grant or session. Every refusal MUST give the same `UNAUTHENTICATED` error and close the stream. Failures MUST be rate limited by source. They MUST NOT lock a client id out for other sources.

##### Endpoint permissions

- Access is denied by default. A request for an endpoint outside the enrolment MUST refuse the whole authentication.
- Every later message MUST be checked against the granted endpoints, and an `LcpAck` MUST name an event delivered to that client.
- A resume cursor MUST replay only events of the same client and a granted endpoint, and for an endpoint that requires a user, of the same user.

##### Connection lifetime

- LMCPC alone sets the expiry, at authentication: the earliest of now plus `lc_session_max_seconds`, `max_lifetime_seconds`, the end of the key's validity and, when a user token is used, its `exp`.
- LMCPC MUST NOT issue a credential. The authority is the authenticated stream, which MUST close at the expiry.
- There is no renewal inside a stream. To continue, the LC opens a new stream with a new handshake, and resumes with its cursor. It SHOULD do so when the time left is the smaller of 60 s and half of the lifetime.
- A new authenticated stream of the same client takes over the endpoints it asks for, and LMCPC closes the older stream. Requests in progress and undelivered events move to the new stream only for a granted endpoint and, for an endpoint that requires a user, only when the user is the same; otherwise they fail.
- Revoking a key or client, or removing an endpoint or user permission, MUST close the affected streams at once.
- LCP does not rekey. LMCPC MUST close a stream before 2^20 messages or 1 GiB in either direction.

| LMCPC setting (never advertised or negotiated) | Default | Range |
|---|---|---|
| lc_session_max_seconds | 900 | 60 – 86 400 |
| lc_auth_timeout_seconds | 10 | 1 – 60 |
| lc_max_pending_auth | 16 | 1 – 1 024 |

##### User validation (optional)

- An endpoint MAY require a user. The LC then sends an OpenID Connect ID token (at most 16 KiB) in `LcpHello`, got from its identity provider by any OpenID Connect flow.
- LMCPC MUST read it only after the handshake has proven the client's key.
- Providers (issuer, expected audience, allowed algorithms) come only from LMCPC's managed list, changed only by a signed Admin decision. LMCPC MUST validate the token as OpenID Connect Core says, and MUST refuse `none` and every shared-secret algorithm.
- Provider keys MUST be fetched only over HTTPS from the configured issuer, with no redirects, with size and time limits, and refetches caused by unknown key names MUST be rate limited. Without a usable key the check MUST fail.
- An operator grants a user, named by issuer and subject, to endpoints through the Admin interface. For such an endpoint both the client and the user MUST be allowed.
- The token MUST NOT be stored, logged or sent onward.


#### Concept flow mapped to steps

| Concept flow step | Protocol messages | Steps |
|---|---|---|
| EMCPB↔LMCPC `Start_EMCPC_Connection` | Noise XX hop handshake on the control call | 1–3 |
| EMCPB `Waits_LMCPC_keys`, `Validate_Reject_Keys` | `IdentityPayload` (certificate and API key signatures), `HandshakeResult` | 2–4 |
| Requested whitelist at both ends | `WhitelistRequest` / `WhitelistResult`, operator approval | 5–6, 8–9 |
| EMCPC↔EMCPB `Authenticate_EMCPC_Connection`, `Hear_EMCPC_Connection` | Hop handshake, then `OpenSession` | 8–10 |
| EMCPB `Create_EMCPC_Connection` | `SessionReady`, session calls, E2E handshake | 11–15 |
| EC↔EMCPC `Verify_Client_Keys`, `Validate_CERT`; LMCPC `Request_Validate_CERT` | Each endpoint verifies the other's identity payload and revocation | 13–14 |
| LMCPC↔LC `Listen_LEM_Requests`, `Requets_Authentication` | LCP `Subscribe`: Noise XX with `LcpHello` in message 3, then `LcpSession` (Local client authentication) | 16 |
| EMCPB `Transport_LEM`, LMCPC `Sent_LEM` | Sealed `LemChunk`s forwarded unchanged | 18–23 |
| EC `Receive_LEM` | JSON-RPC result from the reassembled, CRC-checked LEM | 24 |

