# ADR 0027: Local clients authenticate the channel with Noise; OpenID Connect validates users

Status: Accepted · Date: 2026-12-01 · Source: David, 2026-12-01

## Context

The protocol admits a local client (LC) with a stored token in `LcpHello`. Whoever holds the token is accepted, and the token is not tied to a client or to its endpoints. Constitution II forbids bearer and shared-secret keys. The token also has no defined way to reach a client, above all one on another device.

## Owner's rulings (2026-12-01)

1. A simplified form of OpenID is the right choice, so that user management can move to a major off-the-shelf identity provider.
2. A bearer token does not break the policy at the user identity level: it only validates a user. Channel authentication stays separate.
3. **There is no contradiction with the constitution.** OpenID is needed for user management, and Noise stays at the connector protocol level. The link between a local client and the connector uses Noise too.
4. Earlier the same day: a local client gets no shared-key exception; an API key only identifies an already enabled client; what proves a session is made during that session; authentication is checked at that point and sets how long the connection lives.
5. Confirmed: OpenID Connect handles user identity; the ID token travels inside the encrypted connection and cannot connect on its own or add permissions. An open connection coming from anywhere must not be trusted blindly. This is Constitution II, "trust is cryptographic, never positional": neither an open connection nor where it comes from, the same machine included, is a reason to trust it.

The constitution was not amended for this ruling. Later the same day the owner approved Constitution 2.9.0, which writes most of this reading into Principle II. How this record reads Principle II:

- Identity on a channel is proven inside Noise, here too. TLS is never identity.
- The three factors are for node peers: the EMCPC, the bridge and the LMCPC, which have certificates. A local client is not a node. It has no certificate and needs no IP approval.
- "Bearer and shared-secret keys MUST NOT be implemented" is about what authenticates a channel. An OpenID Connect token is not such a key: it only validates a user on a channel that Noise has already authenticated.

Constitution 2.9.0 states the last point. That a local client is not a node is still this record's reading.

## Acceptance

On 2026-12-01 the owner accepted this record, its proposed time and size limits, optional TLS under Noise, the connector's separate LCP key, the takeover by a new stream and the logging of users by a keyed hash. Acceptance is not readiness to ship: see Consequences. Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.

## Decision

Two layers. The first is always required. The second only adds a condition.

| Layer | Question | Proof | Bearer allowed |
|---|---|---|---|
| 1. Channel | Which enrolled client is on this connection? | The Noise handshake with the client's own static key | No |
| 2. User (optional) | Which person is using it? | An OpenID Connect ID token | Yes, only inside a channel that layer 1 has authenticated |

A user token MUST NOT open a connection, replace layer 1 or add a permission.

### Channel

- The LC and the LMCPC run `Noise_XX_25519_ChaChaPoly_SHA256` inside the `Subscribe` stream, on the same host (Unix socket or named pipe) and on a trusted LAN (TCP) alike. The LC is the initiator.
- The prologue is `mcpbridge/v1/lcp`, one zero byte, then the audience, `urn:mcpbridge:lcp:<deployment>:<node>`. A handshake made for another purpose or another connector fails.
- Each side's identity is its static X25519 key. Noise XX proves that each side holds its private key, with fresh keys on every connection. No identity signature is used.
- File and pipe permissions stay as an extra control. They are never identity. The TCP listener is off by default. TLS MAY run underneath as plumbing only.
- After the handshake, everything is encrypted with the Noise transport keys.

| Step | From | Handshake message | Payload |
|---|---|---|---|
| 1 | LC | XX message 1 | Empty, since it is not encrypted |
| 2 | LMCPC | XX message 2 | Empty. The LC checks the LMCPC's static key against its pin, and stops here if it differs, before its own identity is sent |
| 3 | LC | XX message 3 | `LcpHello`: protocol version, client id, wanted endpoints, resume cursor, optional shortest lifetime, and a user ID token only when needed |
| 4 | LMCPC | First transport message | `LcpSession`: the expiry and the granted endpoints. Events may flow only now |

The connector checks, in this order: message sizes; that message 3 passes the handshake; that the client's static key is enrolled, valid and not revoked; that the client id matches that enrolment; the protocol version; the endpoints; the user token; then it sets the expiry. Before message 3 passes, no enrolment, grant or session changes. Every refusal gives the same `UNAUTHENTICATED` error and closes the stream. Failures are limited by source, and never lock a client id out for other sources.

A recorded handshake is useless on another connection, because the connector's ephemeral key is new each time.

### Enrolment

1. The LC makes an X25519 key pair itself. The private key never leaves it.
2. The LC shows an enrolment request: a name, its public key, the key's fingerprint (SHA-256 of the 32 raw bytes) and the endpoints it wants.
3. An operator with the Admin role registers it through the Admin interface, comparing the fingerprint outside the request, and sets the client id, the allowed endpoints and the end of validity. The decision is signed (Constitution IV).
4. The connector returns an enrolment bundle: client id, audience, address and the connector's LCP static public key, which the LC pins. It holds no secret, but it must arrive unchanged.

There is no self-enrolment over the network. A client may have two valid keys at once, for rotation. The connector stores public keys only, refuses a low-order key, and keeps its own LCP private key in the secret store. That key is used only for LCP.

This key is not an API key: it signs nothing, and ADR 0003 is unchanged.

### Endpoint permissions

- Denied by default. A client reaches only the endpoints in its enrolment.
- A request for any other endpoint refuses the whole authentication. Nothing is silently dropped.
- Each later message is checked against the granted endpoints, and an acknowledgement names an event delivered to that client.
- A resume cursor replays only events of the same client, of a granted endpoint and, for an endpoint that requires a user, of the same user.

### Connection lifetime

- The connector alone sets the expiry, at authentication: the earliest of now plus `lc_session_max_seconds`, the client's requested maximum, the end of the key's validity and, when a user token was used, its `exp`.
- No credential is issued. The authority is the authenticated stream itself, and it ends at the expiry.
- **There is no renewal inside a stream.** To continue, the LC opens a new stream, with a new handshake and a current user token, and resumes with its cursor. It SHOULD do so when the time left is the smaller of 60 s and half of the lifetime.
- A new authenticated stream of the same client takes over the endpoints it asks for, and the older stream closes, so an endpoint not asked for again goes offline. Requests still in progress and undelivered events move to the new stream only for a granted endpoint and, for an endpoint that requires a user, only when the user is the same. Otherwise they fail.
- Revoking a key or client, or removing an endpoint or user permission, closes the affected streams at once.
- LCP does not rekey. The connector closes a stream before 2^20 messages or 1 GiB in either direction, and the LC reconnects.
- Each sealed LCP message, in either direction, fits in one Noise message of at most 65 535 bytes, so each side splits what it sends to fit.

| Setting of the connector (never negotiated) | Default | Range |
|---|---|---|
| `lc_session_max_seconds` | 900 | 60 – 86 400 |
| `lc_auth_timeout_seconds` | 10 | 1 – 60 |
| `lc_max_pending_auth` | 16 | 1 – 1 024 |

The user token is at most 16 KiB. Enrolment lasts at most 365 days.

### Layer 2: user validation

- An endpoint may require a user. The LC gets an ID token from an identity provider by any OpenID Connect flow. The connector never sees a password.
- The token travels inside `LcpHello`, which Noise encrypts to the verified connector. It is read only after the handshake has proven the client's key.
- The connector keeps a managed list of providers: issuer, expected audience and allowed algorithms. Adding, changing or removing one is a signed decision through the Admin interface, with the management UI to edit the list (spec 006, pending). Nothing in a message can add one.
- The connector validates the ID token as OpenID Connect Core says: exact issuer, expected audience and authorized party, signature by a key of that issuer, and expiry. Only listed asymmetric algorithms are accepted; `none` and every shared-secret algorithm are refused.
- Provider keys are fetched only over HTTPS from the configured issuer, with no redirects, with size and time limits, and cached. How often a token that names an unknown key can cause a new fetch is limited. Without a usable key, the check fails closed.
- An operator grants a user, named by issuer and subject, to endpoints through the Admin interface. For an endpoint that requires a user, both the client and the user must be allowed.
- The token is never stored, logged, or sent onward. Logs name the issuer and a keyed hash of the subject.

A connector that uses no provider still works: layer 1 needs no outside service.

## Relation to the blocked identity design

Identity between nodes cannot be built as written, because it signs a handshake hash before the handshake ends ([analysis](../security/identity-signature-analysis.md)). LCP does not depend on it: a client is recognised by its static key, which Noise itself proves. **This record does not decide identity between nodes.**

## Moving to an off-the-shelf provider

| Part | How it moves |
|---|---|
| User management | Point the provider configuration at any provider that issues signed OpenID Connect ID tokens with asymmetric keys. **Not tried with any provider** |
| Channel authentication | It does not move. It stays Noise, run by the connector |

## Options not chosen

| Option | Reason |
|---|---|
| A stored or rotating token | Whoever holds it is accepted, and it must be shared |
| A bearer token as the client's only proof | It would authenticate the channel by possession |
| TLS with a pinned server key and a signed JWT challenge (the first draft of this record) | It proved the client's identity outside Noise. The owner keeps Noise at the connector protocol level |
| Client certificates in TLS | It would make TLS the identity |
| An identity payload with signatures, as between nodes | It depends on the blocked design, and a static key needs no signature |
| A full OpenID Connect provider inside the connector | A new HTTP surface and much more to secure |
| Renewal inside a stream | A new handshake does the same with no second protocol |
| A JWT access token for the user layer | Not every provider issues one in a readable form. An ID token is meant for the client application, so the connector accepts only the audience configured for this use |

## Consequences

- `LcpHello.local_token` is removed and its number and name are reserved. `LcpUp` and `LcpDown` now carry Noise bytes, and their old fields are reserved. The change is not compatible with the old exchange. Nothing implements LCP yet.
- The protocol, the `.proto` file and spec 005 describe the new exchange. "Authenticated TLS" is no longer how an LC on a LAN is admitted. [ADR 0020](0020-local-ui-on-ipv4-and-ipv6-loopback.md) mentions it when describing that connection; its decision about the local UI is unchanged.
- No signing or JWT library is needed for the channel. User validation needs a maintained JWT and provider-key library in each stack. None is chosen. Each needs a licence check, a compliance register entry and a security notice (Constitution XIII) before use.
- Both copied Noise libraries are now used for a third purpose. The Node library does not expose the peer's static key, so it needs a small change, recorded and tested as Constitution XIII requires.
- Test vectors are needed in `testvectors/lcp-auth/`: a handshake with fixed keys and this prologue, and refusals for a wrong prologue, wrong server key, unknown or revoked client key, wrong client id, wrong endpoint, a replayed message and each bad user token.
- Enrolment and user grants are operator decisions, so they must not ship before signed audit entries (change guide SEC-08) and multi-factor sign-in (spec 006) exist.

## Risks that remain

- A stolen client private key works until it is revoked or expires.
- A stolen user token, presented through an enrolled client, passes as that user until it expires.
- Disabling a user at the provider takes effect only when the token or the connection expires.
- The connector shows its LCP public key to anyone who starts a handshake. It is not a secret, but it identifies the connector.
- Whoever can reach the listener can fill the waiting places for up to the time allowed to answer, and keep other clients out. How a source is told apart on a socket or named pipe is not settled.
- The Admin interface in this change cannot list user grants. The plan must add that, so that an Auditor can review them.
- This design has had no external security review.

## Validation (2026-12-01)

Reviewed again by its author against the constitution, the protocol, spec 005 and the `.proto` file. This is not an independent or external review.

| Check | Result |
|---|---|
| Faults found and fixed | A stream that took over could receive another user's work in progress; only the connector was told to split messages to the Noise size; provider keys could be fetched again without limit |
| Constitution II (2.9.0) | Passes: the channel is authenticated inside Noise, access is denied by default, and the user token is read only inside that channel. That a local client is not a node, and so needs no certificate or IP approval, is this record's reading |
| Constitution IV | Passes as a condition: enrolment and grants cannot ship before signed audit and multi-factor sign-in exist |
| Constitution XIII | Passes as a condition: the Node library change and the token libraries need their records first |
| Unmanaged connections | Every client is enrolled by an operator and every user is granted. Before that, only the handshake is answered |
| Not verified | Nothing is built or tried; there are no vectors yet |

## Open questions

- Which providers must be tried before this is called portable?
