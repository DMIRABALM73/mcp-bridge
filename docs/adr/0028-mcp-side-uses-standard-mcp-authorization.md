# ADR 0028: The MCP side uses standard MCP authorization, so that any MCP client can connect

Status: Accepted · Date: 2026-12-01 · Source: David, 2026-12-01

## Context

The EMCPC serves MCP to the external client over stdio, Streamable HTTP or an in-process Node transport. For Streamable HTTP, the protocol said only that the EMCPC listens on localhost.

## Owner's rulings (2026-12-01)

1. An open connection coming from anywhere must not be trusted blindly.
2. By transitivity, the same rules apply to the MCP side.
3. User identity is now settled with OpenID Connect. The MCP side must let any LLM client or host use it, with the proper check, or ask for its own when that is mandatory.

4. Confirmed: a standard MCP client's access token is enough as the calling program's proof on the MCP side. This is what the project is solving: a back-to-back bridged MCP that connects sites over a secure interoperation channel.
5. On "ask for their own": some LLM hosts and services enforce their own trusted OAuth connections, so **they** may need to manage the authentication.
6. The token lifetime limits are accepted: one hour at most by default, set between 5 minutes and 24 hours.
7. Confirmed: a request with an invalid origin is refused, and a request with no origin still has to pass the token check. A cross-origin (CORS) type check is needed for any connection from outside the local network.
8. Confirmed: no website is allowed until an operator adds it. **Unmanaged connections are not allowed.** The constitution is to be reviewed again.
9. Confirmed: addresses match exactly, with no wildcard or pattern, and `null` is nothing to connect.
10. Confirmed: no cross-site browser cookies. They can be tampered with by a man in the middle. The exposed surface must be reduced, never increased.
11. On the MCP versions and the removal of sessions: "consider this obsolete".
12. Both records are to be reviewed and validated again before the owner is asked to commit to them.
13. The constitution wording proposed in this record is approved.
14. Yes, a user an operator granted, with a token from an allowed authorization server, makes a connection managed. This is why any particular LLM provider needs to be handled as a plugin, or tailored MCP host.
15. The MCP assumptions were made without enforcing the rules and specifications of revision 2026-07-28. Any documentation and rules that do not match it are outdated ([ADR 0029](0029-mcp-binding-follows-revision-2026-07-28.md)).
16. Yes, adding websites or identity providers needs a signed administrator decision, and they should be editable in the management UI, as pending work.
17. Agreed: a hosting platform's front proxy may see access tokens after an explicit operator choice, with the exposure documented. Compliance with current OpenID and MCP rules brings this with it.
18. Allowing a connection that proves no user or caller violates the constitution's principles. It is denied unless an operator gives signed approval for that endpoint.
19. Agreed to the sentence proposed for Principle II, but the user needs a warning about this condition (constitution 2.11.0).

## Acceptance

On 2026-12-01 the owner accepted this record with its remaining details. Acceptance is not readiness to ship: see Consequences. The open questions below are left for later work. Specs and plans treat this record as settled. Reopening it needs a new ADR that supersedes this one.

## Decision

Follow the [MCP authorization specification](https://modelcontextprotocol.io/specification/2026-07-28/basic/authorization) (revision 2026-07-28) and invent no sign-in beside it. Where this record is stricter, it says so.

### Streamable HTTP

- Authorization is **required** from the same machine too, for every request with two exceptions that perform nothing: a cross-origin preflight, and reading the protected resource metadata, which a client needs **before** it can have a token. The metadata holds only what sign-in needs. The MCP specification makes it optional; this project is stricter, because of ruling 1.
- The EMCPC is an OAuth 2.1 resource server. It publishes protected resource metadata (RFC 9728), answers a request with no valid token with 401 and a `WWW-Authenticate` challenge that points to it, and answers a missing permission with 403 `insufficient_scope`.
- The access token comes in the `Authorization: Bearer` header of **every** request, never in the address. A connection, a session id or an origin admits nothing.
- The authorization server is any one that is on the EMCPC's managed list and that offers OpenID Connect discovery or RFC 8414 metadata.
- The EMCPC checks signature, issuer, expiry, scope, and that the token was issued **for this MCP endpoint**. An ID token, or a token for another service, is refused.
- The EMCPC refuses a token whose lifetime, from issue to expiry, is longer than its own configured maximum (`mcp_max_token_lifetime_seconds`, default 3 600, range 300 to 86 400; ruling 6).
- The EMCPC validates the `Origin` header whenever a request carries one, and answers 403 to an invalid one. A request with no `Origin`, as a server or a command-line client may send, is not refused for that reason; it still needs a token (ruling 7). The cross-origin rules are below.
- Only asymmetric signature algorithms from the configured list are accepted. An unsigned token, and a shared-secret signature (HMAC), are refused. A token with no `iat` or no `exp` is refused, because its lifetime cannot be checked.
- **An open response is not trusted longer than its token.** Any response or stream that a request opened ends no later than the token's expiry, and at once when the user's grant is removed.
- **A bridged session belongs to one user.** A bridged session, and any handle of the bridge that a client sends back, is bound to the issuer and subject that created it. Another user's valid token cannot use it.
- Before a token has passed, the listener bounds the size of headers and bodies before parsing them, limits failures by source, and limits how often an unknown key name can cause the provider's keys to be fetched.
- The EMCPC sets no cookie and accepts no cookie as proof of anything.
- It listens on loopback by default. Any other address is off by default. A listener reached from outside the machine is HTTPS, ended by the EMCPC, by a front proxy that the operator runs on the same host, or by the hosting platform's front proxy.
- A hosting platform's front proxy is allowed only after the operator chooses it in a signed decision, with the exposure documented (ruling 17): that proxy sees the access tokens and the MCP messages between the client and the EMCPC in the clear. It does not touch the connector channel, which stays Noise.

### Managed lists (rulings 14 and 16)

A connection on the MCP side is managed when its authorization server is on the managed list, its user was granted by an operator and, for a browser, its origin is listed. The client program is not enrolled one by one. Adding, changing or removing an authorization server, an allowed origin, a user grant, an approval for an unproven local caller or the hosting proxy choice is a decision through the Admin interface, with sign-in with a second factor, a role and a signed audit entry (Constitution IV). The management UI edits these lists. This is pending work (spec 006, FR-006-12). Until it exists, nothing here is built or shipped.

### Cross-origin (CORS) check

Ruling 7 needs it for any connection from outside the local network. **It applies on every HTTP listener.** The EMCPC cannot safely judge where a request came from: behind a front proxy on the same host, every outside request looks local. This also keeps Constitution II's rule that trust is never positional.

- Allowed origins are an exact managed list of the EMCPC: scheme, host and port. The list is empty by default, so every browser origin is refused until the operator adds it. Wildcards, patterns and `null` are not accepted, and a request whose origin is `null` is refused (rulings 8 and 9).
- A request whose `Origin` is not listed gets 403 and no cross-origin headers. The server refuses it itself and does not rely on the browser.
- A preflight (`OPTIONS`) from a listed origin is answered without a token, because a browser sends none. A preflight performs nothing and never reaches MCP processing.
- For a listed origin, the response names that exact origin, varies by origin, allows only the methods and request headers that the transport uses, and lets the client read the `WWW-Authenticate` challenge. Cookies and other browser credentials are not allowed (ruling 10).
- The protected resource metadata follows the same origin list.

A cross-origin check controls what web pages may do. It cannot stop a program that is not a browser, which can leave out or forge the origin. The access token is what stops that program, and it is required on every request.

### Hosts that manage the sign-in

An MCP host may manage the whole sign-in itself: it registers its client, sends the user to the authorization server, keeps and refreshes the tokens, and sends the access token to the EMCPC.

- The EMCPC is only the protected resource. It asks for nothing beyond MCP authorization: no extra step, header or key of ours, and no registration with us.
- It never holds a host's client secret or refresh token. Where a host uses a secret, the host and the authorization server hold it.
- The client is registered in whatever way the host and the authorization server both support: registered in advance, a client ID metadata document, or dynamic registration (deprecated by the MCP specification, still used).
- The protected resource metadata names the resource **exactly** as the address that users enter in their host, path included, and lists the intended authorization server first.
- The EMCPC answers a request that needs sign-in with status 401, never with a success status.
- A hosted service calls from its own network. To serve one, the operator must publish the EMCPC at a public HTTPS address, and the authorization server must be reachable from that network too.
- A host's published network addresses, or a client certificate that it presents, MAY narrow who reaches the listener. They are never identity and never replace the token (Constitution II).

The authorization server is the operator's choice. It must offer what the chosen hosts require; that is a condition on the provider, not work for the EMCPC. Common needs are PKCE with `S256`, discovery metadata, a registration way the host supports, the host's exact redirect addresses, the requested resource copied into the token's audience, and refresh tokens.

### Host profiles (plugins)

Each LLM provider or MCP host with needs of its own is handled as a plugin, a tailored host profile (ruling 14). As with engine plugins (ADR 0018), a profile is data that selects built-in behaviour. It never loads code. A profile MUST NOT weaken a check in this record or admit an unmanaged connection, and it cannot by itself add an origin or an authorization server: what it needs allowed is added by a signed operator decision. The protocol and the requirements name no product (Constitution XIV). The profile format is not designed yet and needs its own spec work.

### stdio and in-process

- stdio has no listener. As the specification says, it does not use the HTTP flow and takes credentials from its environment. With the in-process Node transport, the host application passes them.
- **Denied by default** (ruling 18). A request is refused unless it carries a user token, checked in the same way as on HTTP, or an operator has given signed approval for that endpoint to serve a local caller that proves nothing.
- Such an approval covers one endpoint, is a managed decision like the lists above, can be withdrawn, and takes effect at once. It never applies to Streamable HTTP or to LCP.
- **The user is warned** (ruling 19): before the approval is signed, naming the endpoint and saying that whatever starts the process can use it without proving anything; at every start while an approval is active; and wherever approvals are listed. The warning is never preselected as accepted and cannot be turned off. Over stdio it goes to standard error, never to the protocol output, and in-process it goes to the host's log. The audit entry says that it was shown.
- Over stdio the token comes from the environment or from the EMCPC's own sign-in.

## How this keeps the layers separate

| Layer | On the MCP side |
|---|---|
| Connector channel | Unchanged: Noise, certificate, API key and IP approval between the EMCPC, the bridge and the LMCPC. The external client's token never opens, changes or replaces it |
| User | The access token says who is asking, on each request. It only narrows: a user reaches an endpoint only if an operator granted it **and** the EMCPC's own identity may reach it |

The token is never stored, logged, sent across the bridge, or passed to a local server or engine. The MCP specification also forbids accepting or passing on tokens meant for others.

## Where the MCP side differs from local clients

On LCP, a client proves its own key inside Noise before any user token is read. A standard MCP client cannot do that. **On the MCP HTTP side, the bearer access token is the only thing the calling program presents.** A stolen token works for anyone who can reach the listener, until it expires, within that user's permissions. The limits on this are the required audience, a short lifetime, the loopback default, the `Origin` check and TLS. The authorization pages read for this record do not describe tokens bound to a client's key (DPoP).

**The owner accepted this** (ruling 4). It goes further than ADR 0027, where a user token is read only inside a channel that Noise has already authenticated. Here the token admits a user's request to the EMCPC. It still never admits a program to the connector protocol, which stays Noise. The constitution check below says what its text still needs.

## Options not chosen

| Option | Reason |
|---|---|
| No authorization on localhost | Trusts a connection because of where it comes from |
| An `Origin` check alone | Stops other websites, not another local program |
| A key or token of our own for MCP clients | No standard client would support it, and it would be a shared secret |
| Noise on the MCP side | Standard MCP clients and hosts could not connect |
| Accepting an ID token as the access token | An ID token is issued to the client, not for this endpoint |

A consequence of ending a response at the token's expiry: a long call, such as a long model reply, is cut if the token expires first. The EMCPC then cancels the request, and the client retries with a new token.

## Portability

Any client that follows MCP authorization should work without custom code, and any authorization server that meets the specification can be configured. **Neither has been tried.** Providers differ in client registration and in whether they issue a token for a named resource. A provider that cannot name this endpoint as the audience cannot be used. Access tokens are signed JWTs that the EMCPC checks itself; opaque tokens that need introspection are not covered.

## Consequences

- The protocol and spec 005 (FR-005-25 to FR-005-36) say this. The `.proto` file does not change.
- Both stacks need maintained libraries for token and provider-key checks, with the licence, register and security notice duties of Constitution XIII. None is chosen.
- Operators need a way to grant users to endpoints on the EMCPC, and to list and remove those grants. The Admin interface in the `.proto` file does not cover the EMCPC's grants clearly yet; the plan must.
- The protocol's event table now lists the MCP side's events.
- Nothing is built until tasks exist.

## MCP revision

Revision 2026-07-28 is authoritative (ruling 15). It removes protocol sessions, `Mcp-Session-Id` and the `initialize` handshake, among much else. What changes in the bridge is in [ADR 0029](0029-mcp-binding-follows-revision-2026-07-28.md). The pages read did not state whether the revision is marked as the latest. The specification also lets a client and a server agree on authentication of their own; this record does not use that.

## Constitution check (2026-12-01, against 2.11.0)

| Principle | Result |
|---|---|
| I. Spec first | Passes: the spec changes before any code. Plan and tasks for spec 005 are still to be written |
| II. Trust is cryptographic, never positional | Passes after amendment 2.9.0, which the owner approved (ruling 13): the bearer token identifies a user on each request, from an allowed authorization server, for this endpoint, short-lived, for a granted user. Without a credential only the preflight and the protected resource metadata are answered |
| II, stdio and in-process | Passes since 2.11.0: denied by default; a caller that proves nothing is served only on a transport with no listener, for an endpoint approved by a signed decision, with the user warned (rulings 18 and 19) |
| III. The bridge cannot read | Passes: the token never reaches the bridge |
| IV. Humans decide | Passes as a condition: the managed lists change through the Admin interface with signed decisions, which is pending work |
| VIII. Observable without leaking | Passes: the events are in the protocol; tokens are never logged |
| XIII. Vendoring and libraries | Passes as a condition: no library is chosen or added yet |
| XIV. Agnostic by design | Passes: products appear only in this record, as labelled reference examples; a need of one product belongs in its host profile |

Current code does not meet the new Principle II: the connector's `/api/approvals` and `/api/status` and the bridge's `/healthz` answer without a credential (tasks T006-015 and T003-023).

## Reference examples (read on 2026-12-01)

These are examples of hosts that manage the sign-in. Nothing in the protocol or the requirements depends on either (Constitution XIV). Their pages can change, and neither was tried.

| Reference example | What its page asked for that shaped this record |
|---|---|
| [Claude connectors](https://claude.com/docs/connectors/building/authentication) | A 401 challenge; the `resource` value exactly as the user enters the address; only the first listed authorization server is used; PKCE `S256`; client ID metadata document, dynamic registration or a client registered in advance; its own redirect addresses; authorization server reachable from its published address range; no machine-to-machine grant |
| [OpenAI hosts](https://developers.openai.com/plugins/build/auth) (part of the page was read only as a summary) | A token check on every request; PKCE `S256`; a `resource` parameter copied into the audience; client ID metadata document or dynamic registration; in some cases the issuer parameter of RFC 9207; an optional client certificate; no machine-to-machine grant or custom API key. The page points to MCP revisions 2025-11-25 and 2026-07-28 |

## Open questions

- Does "they may need to manage the authentication" also cover a local MCP server that requires its own authorization from the MCP proxy?
- Which hosts and providers must be tried first?
- The format and the checks of a host profile.
