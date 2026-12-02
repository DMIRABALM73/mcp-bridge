# MCP Cross-Connect Bridge Protocol v0.3

> Normative protocol for the MCP Cross-Connect Bridge. Diagrams are redrawn in Mermaid in `docs/architecture/`. Feature specs under `specs/` implement this text.

## Overview

The bridge lets an external MCP client reach MCP servers and local LLM engines that sit behind NAT on dynamic IPv4 or IPv6 addresses, with traffic flowing both ways over one encrypted, multiplexed stream. In the default relay mode the local side only dials out, so no inbound port is opened at home or on-site; the other modes are under Deployment modes.

**Target use cases:** remote tools and agents calling a privately hosted LLM engine, whether it has its own HTTP API or an OpenAI-compatible one, and local agents calling out to remote MCP tools over the same channel.

### Glossary

Each session's channel also gets a dynamic name, `EMCH-` plus 8 RFC 4648 Base32 characters (upper-case, unpadded) of the session's E2E transcript hash, new for every session and every rekey. Logs and the client UI can tell sessions apart without showing node ids or linking one session to the next.

| Code | Name | Role | Runs where |
|---|---|---|---|
| EC | External Client | The app or agent that wants to use a local MCP server or model | Anywhere on the internet |
| EMCPC | External MCP Client | Protocol endpoint on the EC side; verifies keys, validates CERT, receives LEM | Embedded in or beside the EC |
| EMCPB | External MCP Bridge | Public rendezvous and relay with a stable DNS name; authenticates both sides and routes frames | A third host, or the external or local side (see Deployment modes) |
| EMCH | Encrypted MCP Channel | gRPC calls (or one WebSocket) carrying Noise-encrypted Protobuf frames, with sealed end-to-end payloads | Between EMCPC and EMCPB, and between EMCPB and LMCPC |
| LMCPC | Local MCP Bridge Connector | Agent on the private network that dials out to EMCPB and keeps the channel open | Next to the local MCP server or LLM engine |
| LC | Local Client | The local MCP server, LLM engine adapter, or local app that consumes and produces events | Private network |
| LCP | Local Client Event Poll | The interface where LC long-polls or streams LEM from LMCPC | Loopback or LAN, between LC and LMCPC |
| LEM | Local Event Message | The unit of work: a wrapped MCP JSON-RPC message or event, with ids, CRC, and chunk info | Carried end to end |
| CERT | Certificate | X.509 identity per node from any CA; proven on the Noise session and pinned by fingerprint | Every EMCPC, EMCPB, LMCPC |

## Architecture and topology

EMCPB is a role, not a fixed host: as with an OpenVPN server, it can run on a third host, on the external side, or on the local side. Whichever node holds the role listens on a reachable address and every other node dials out to it. The drawing below shows the default relay mode; the three modes are compared under Deployment modes.

An EC talks plain MCP JSON-RPC to its EMCPC; the LC sees LEMs through the LCP interface on LMCPC. Each hop is configured as `listen` or `dial`, independent of the node's role. Every routing key is prefixed with the deployment id from the certificate, so two deployments sharing a relay cannot reach each other's endpoints.

### Reference model: OpenVPN

The trust and connection model follows OpenVPN closely, with one change: OpenVPN's server must be reachable, so here that role moves to EMCPB and the local server (LMCPC + LC) stays passive, never accepting inbound connections.

| OpenVPN | This protocol |
|---|---|
| easy-rsa CA, server and client certs | Project CA, a CERT per EMCPC, EMCPB, LMCPC |
| `verify-x509-name`, `remote-cert-tls` | SPKI fingerprint pin + node id in SAN |
| `tls-auth` / `tls-crypt` static HMAC key | API key: an Ed25519 signature bound to the handshake; no shared key |
| `client-config-dir` per-client rules | Per-node scopes and `allowed_clients` on each Endpoint |
| `float` (client may change address) | Active-IP whitelist re-requested on reconnect |
| `keepalive 10 60` | `Ping`/`Pong` every heartbeat, 3 misses close |
| `crl-verify` | `Request_Validate_CERT` against EMCPB's revocation list |
| `persist-tun`, auto-reconnect | Session resume by `session_id` and last `ack` |
| Server pushes routes to passive clients | EMCPB routes `OpenSession` to the LMCPC that registered the endpoint |

Unlike OpenVPN, this is not a network tunnel: it carries MCP messages (LEMs), not IP packets, so no TUN device or admin rights are needed on either end.

### Deployment modes

Pick the mode by which side can keep a reachable listener; the protocol, trust checks and end-to-end encryption are the same in all three.

| Mode | Listener needs | Fits | Watch out for |
|---|---|---|---|
| A. Relay | A public host with static DNS | Both ends on dynamic IPs or behind NAT | One more host to run and patch |
| B. External side | The external host accepts inbound HTTPS | Your example: an external client on a shared host that runs only Node.js | Shared hosts often allow only HTTP/1.1, so use the WebSocket binding |
| C. Local side | A reachable local address (port forward, static IP or dynamic DNS) | On-site servers with a fixed address, closest to classic OpenVPN | Opens an inbound port on the private network |

In mode B the Node build of EMCPC also carries the EMCPB listener and the minimum client functions (trust warnings, approvals), so a separate bridge host is not needed.

When the bridge role is co-located with an endpoint (modes B and C), the hop between them runs in-process but MUST keep every check: hop handshake, identity, approval and the E2E handshake. Code paths stay identical across modes, and the sequence under Session flows applies unchanged.

Mode B is allowed only when the shared host protects the session metadata it sees:

- The bridge role MAY run inside the site's own process, isolated in a worker thread that alone holds its keys; where the host allows, a separate background process with its own account is stronger.
- Metadata at rest (SQLite and log files) is encrypted, and admin views of it require operator login.
- Node ids and endpoint ids shown to the bridge can be opaque aliases, so the host learns which sessions exist but not what they are.
- If the host cannot meet these conditions, use mode A with a separate relay instead.

**Mode B is provisional until a spike passes on the actual target host.** Typical shared hosts do not let a Node app own an HTTP/2 port, so mode B is expected to be WebSocket-only, and some hosts cut idle WebSockets after 30–60 s. The spike runs a Node WebSocket listener with 15 s heartbeats for 24 hours and must show:

| Check | Pass when |
|---|---|
| Connection lifetime | Held 24 h with heartbeats, or reconnects in under 5 s when the host cuts it |
| Background process | The bridge runs as a process separate from the public web app, and survives host restarts |
| Secret storage | Private keys can be kept outside the web root, readable only by the service account |
| Encrypted storage | SQLite and log files can be encrypted at rest |
| Native modules | The chosen SQLite, compression and Noise packages load, or their pure-JS/WASM fallbacks work |

If any check fails, that host uses mode A instead. Keys on a shared host are an accepted residual risk, limited by certificates of 7 days or less.

## Trust model

Identity, key proof and encryption all rest on one standard Noise handshake that runs inside the stream, with identity sent encrypted right after it, so they work through any TLS-terminating proxy and in both C# and Node. A peer is accepted only when three factors pass: its certificate passes the trust policy, it proves its API key, and an operator has approved its current IP prefix. TLS 1.3 stays underneath, but only as transport plumbing.

Every incoming connection is managed and denied by default: it is served only for what an operator has allowed, and only after its proof has passed. An open connection, an address, a network or an origin is never a reason to trust it. Without a credential, a listener MUST answer only what performs nothing and is needed in order to authenticate.

A transport with no listener, which only the process that starts it can use, MAY serve a caller that proves nothing, only for an endpoint that an operator has approved for this by a signed decision. The user MUST be warned about this condition.

### Handshake: Noise XX, then identity messages

Every hop (node ↔ bridge) and every bridged session (EMCPC ↔ LMCPC) MUST start with `Noise_XX_25519_ChaChaPoly_SHA256`, exactly as defined in the Noise Protocol Framework, revision 34. XX is used rather than IK, because a first contact does not know the responder's static key; IK can be added later as a feature.

- Each node has a long-term X25519 Noise static key.
- The payloads of Noise messages 1, 2 and 3 MUST be empty.
- When the handshake has ended, each side sends an `IdentityPayload` as an encrypted Noise transport message: the certificate chain, the API key id, two signatures (one by the certificate key, one by the API key), and its features and limits ([ADR 0030](../adr/0030-node-identity-after-the-noise-handshake.md)).
- Because identity travels encrypted, a proxy or passive observer never sees certificates or key ids, and the bridge never sees the end-to-end identities.
- After the handshake, every frame body on that stream is encrypted with the Noise transport keys. TLS underneath can be terminated by anything without exposing or altering frames.
- The final handshake hash is the channel binding: each identity signature is made over it, so a proof fits one handshake only and cannot be replayed or spliced onto another connection. The hash is not a secret, and knowing it proves nothing. No TLS exporter is needed.

#### Identity messages

| Step | From | Noise transport message |
|---|---|---|
| 1 | Responder | `IdentityPayload` |
| 2 | Initiator | `IdentityPayload`. It MUST NOT be sent before step 1 has passed every check |
| 3 | Responder | `HandshakeResult` on a hop, `SessionAccepted` end to end. It MUST NOT be sent before step 2 has passed every check |

- On a hop the identity is `HopMessage.identity`; end to end it is `E2eMessage.identity`.
- Until both identities have passed, the stream is encrypted but not authenticated. Each side MUST accept only the message that comes next, and MUST close the stream on anything else. A side MUST NOT send application data.
- An identity message MUST fit in one Noise transport message (at most 65 535 bytes), and its size MUST be checked before it is parsed.
- Each wait MUST be limited. The initiator waits at most 10 s for the responder's identity, counted from sending message 3. The limit on the responder's wait for the initiator's identity, and on the initiator's wait for step 3, is 70 s, each counted from sending its own identity, so that the other side can hold a check for 60 s.

#### Signed input and checks

- Each signature MUST be over an ASCII label, with no terminator, followed by the 32 bytes of the final handshake hash. The label is `mcpbridge/v1/<hop|e2e>/<initiator|responder>/<cert|apikey>`: the leg, the signer's role and the factor.
- The verifier MUST build the label from what it expects, never from anything the peer sends.
- The API key and the certificate key MUST be different keys. An API public key equal to the certificate's public key MUST be refused, at enrolment and at verification.

A verifier MUST check an identity in this order:

1. Message size, decoding and protocol version.
2. Every RSA key in the certificates that the peer sent is within the limits (RSA key limits), and the leaf certificate's key has a signature scheme. If not, the certificate is rejected.
3. The certificate signature verifies. Until it does, the verifier MUST NOT hold, count, alert on, accept or pin anything for that certificate.
4. The certificate is rated, revocation included.
5. The API key is found, differs from the certificate key, its signature verifies, and it is valid and has the scope.

#### Signature schemes

The verifier MUST take the scheme from the public key that it has parsed. No field names an algorithm.

| Key | Signature |
|---|---|
| Ed25519 | MUST be verified with the equation without the cofactor, `[S]B = R + [k]A`, with `S` below the group order. A low-order public key MUST be refused in any encoding, at enrolment and at verification. A signature whose `R` is of low order MUST be refused. A verifier MUST NOT rely on a library for the two low-order rules unless the shared vectors show that it refuses those cases ([ADR 0033](../adr/0033-ed25519-verification-without-the-cofactor.md)) |
| ECDSA P-256, P-384, P-521 | With SHA-256, SHA-384 and SHA-512. IEEE P1363 encoding, exactly 64, 96 or 132 bytes. Both high and low S MUST be accepted |
| RSA 3072 to 8192 bits | RSASSA-PSS with SHA-256, MGF1 with SHA-256 and a 32-byte salt, set when signing and when verifying. PKCS#1 v1.5 MUST NOT be accepted |
| RSA 2048 to 3071 bits | The same RSA scheme, only so that a weak key can be held ([ADR 0031](../adr/0031-a-weak-key-is-held-only-if-its-proof-is-defined.md)) |

No other key has a scheme. No elliptic curve below P-256 is listed yet. Signature bytes MUST NOT be used as an identifier or to detect a replay.

#### RSA key limits

An RSA certificate key is within the limits only if its modulus is 2048 to 8192 bits long and its public exponent is odd, from 65537 up to 2^64 − 1 ([ADR 0032](../adr/0032-rsa-keys-have-size-and-exponent-limits.md)).

- A certificate with a key outside the limits MUST be rejected with `CERT_INVALID` and MUST NOT be held.
- The limits, the smallest size included, apply to the leaf key and to the key of every other certificate in its chain.
- A verifier MUST check them in its own code and MUST NOT rely on a library's limits.
- For the certificates that the peer sent, the check MUST come before any signature is verified with any of their keys. A certificate that the platform adds while building the chain MUST be checked once the chain is built and before the result is used.
- The limits are on keys. They do not change how a certificate authority signs a certificate.

#### Users are not part of node authentication

An identity message MUST NOT carry a user token or a user claim. A user token is none of the three factors: it MUST NOT replace, complete or rescue a node check. A node's rating and acceptance MUST NOT depend on a user. User validation belongs to the two edges described under Local client authentication and External side.

### Factor 1: certificates, CA-agnostic, with trust warnings

Any certificate source is allowed: a private CA, an open-source or ACME CA, or a commercial CA. The certificate binds the node id (SAN URI `mcpbridge://<deployment_id>/node/<node_id>`) to the signing key; the signature over the final handshake hash proves possession.

| Trust level | When | Result |
|---|---|---|
| PINNED | Certificate key fingerprint matches a stored pin, and the key meets the minimum key policy | Accept |
| CA_TRUSTED | Chain ends at a root in the OS or configured store, name matches | Accept, then pin |
| PRIVATE_CA | Chain ends at a configured deployment CA | Accept, then pin |
| WARN | Self-signed, unknown CA, nearing expiry (defined below), or a key below policy that can prove possession | Hold; operator decides (see Operator plane) |
| REJECT | Expired, revoked, deployment or node id mismatch, pin changed without a signed rotation notice, or a key with no signature scheme | Close with `CERT_INVALID` |

- Minimum key policy: Ed25519, ECDSA on the NIST curve P-256, P-384 or P-521, or RSA 3072 to 8192 (within RSA key limits). An elliptic curve smaller than P-256 is weak. Any other key type is not allowed.
- A key below policy is held only if Signature schemes defines its proof: today that is RSA from 2048 to 3071 bits. Every other key without a scheme, weak curves included, is rejected. The log of the rejection names the key's algorithm and size or curve, and does not call an unlisted type weak.
- Short-lived certificates (7 days or less, via ACME or step-ca) are RECOMMENDED, and REQUIRED for nodes on shared hosts.
- **Nearing expiry:** by default, a certificate is nearing expiry when the time left until it expires is less than the smaller of 7 days and half of its lifetime (from not-before to not-after).
- An operator MAY set a fixed warning period instead. A fixed period is NOT RECOMMENDED, because one as long as a certificate's lifetime or longer warns as soon as the certificate is issued. It applies only when the operator sets it.
- A certificate that matches a stored pin MUST NOT be held for nearing expiry. The REJECT conditions still apply to it.
- **Key below policy:** a key that can prove possession rates WARN even when it matches a stored pin or the announced next pin. A pin does not make a key stronger.
- Every surface that shows this warning MUST lead with the main reason, naming the type of weakness. It MUST say plainly that this is a security risk, name the key's algorithm and size or curve and the minimum key policy, and recommend replacing the certificate. It MUST NOT make acceptance the default, preselected or recommended choice.
- Accepting a key below policy covers only the connection that is on hold. The next trust check holds the certificate again, and a decision given after the held connection has closed accepts nothing.
- Each trust check is approved on its own. An accepted node connection does not cover the sessions opened over it, and accepting one held check, of a connection or of a session, covers no other. Every surface MUST show what the held check applies to.
- **Held checks are limited.** A verifier MUST limit how many certificate checks it holds at one time: `max_trust_holds_per_peer`, counted for each peer certificate key (default 4, range 1 to 1 024), and `max_trust_holds_total` (default 32, range 1 to 1 024). Each verifier sets these for itself: they are not advertised in `Hello`, and no peer can change them. A check is held, and counted, only after the peer has proven that it holds the certificate key.
- A check over either limit MUST be closed without being accepted, with `TRUST_PENDING`, and MUST be logged. It raises no alert of its own. A place becomes free when a held check is decided or ends.
- Revocation is checked by the verifying node itself (CRL or OCSP), not delegated to the bridge.

### Factor 2: API keys, asymmetric

- An API key is a separately issued Ed25519 key pair with a key id, scopes (connect, publish, subscribe, admin) and validity dates. It can be revoked without reissuing the certificate.
- The node proves it by signing the final handshake hash (Signed input and checks). An API public key of low order MUST be refused at enrolment. Verifiers store only the public key, so a stolen database leaks no usable secret.
- Bearer and shared-secret API keys MUST NOT be implemented; the signature proof covers every case. No bearer or shared-secret credential authenticates a node, a local client or a connector channel. When a bearer token may identify a user is said under Local client authentication and External side.
- Two API keys MAY be valid for a node at once, for rotation.

### Factor 3: IP whitelist with operator approval

- After both identities have passed, the peer sends `WhitelistRequest`. The listener records the address it observes on the socket (or the proxy's verified forwarded address, when configured).
- A first-seen (node id, prefix) pair enters PENDING_APPROVAL. The connection MAY wait up to 60 s for a decision, then MUST close; the request itself is kept for the operator and the peer retries.
- Limits: at most 4 pending connections per prefix and 256 in total.
- In mode A the approver is the owner of the relay host, and a local side (LMCPC) is untrusted until approved: its endpoint registrations are held and no session can reach it.
- Approval lasts `approval_ttl_days` (default 30) for the prefix: IPv4 /32, IPv6 /64. Approved prefixes renew with heartbeats and leave the active list after `whitelist_ttl_seconds` without one, keeping their approval.

### Minimum client functions on the External side

Every EMCPC, including the Node-only shared-host build, MUST:

1. Show trust warnings with fingerprint and reason, and apply the operator profile in force.
2. Show PENDING_APPROVAL state and retry without losing the user's request.
3. Offer approve and deny for incoming first-seen peers when it is the listener (mode B).
4. Show the per-session channel name and peer identity for each open session.
5. Keep the audit log described under Logging and storage.

## Operator plane

Every human decision (approving an address, accepting a trust warning, issuing or revoking keys) goes through one admin interface that is never exposed by default, requires MFA, and records a signed audit entry.

### Admin interface

- `Admin` gRPC service on a separate listener, bound to a Unix socket, named pipe or `127.0.0.1` by default.
- Remote administration MAY be enabled only over the same Noise hop handshake, with an operator certificate and an API key carrying the `admin` scope.
- The CLI and the EMCPC client UI are both clients of this interface; there is no second way in.

### Operators and roles

| Role | Can |
|---|---|
| Approver | Approve or deny IP prefixes and trust warnings |
| Auditor | Read logs, audit entries and session metadata |
| Admin | Everything above, plus issue and revoke API keys, enrol and revoke local clients, grant users to endpoints, manage allowed origins, authorization servers the hosting proxy choice, approvals for unproven local callers and for mirrored headers, register endpoints, change config and add operators |

- Operators sign in with MFA: WebAuthn (preferred) or TOTP. The local CLI also requires the OS account to be in the service's admin group.
- Each decision is signed with the operator's own key and stored in the audit table and the log chain, with who, what, when and from where.

### Trust-warning profiles

| Profile | Accepting a WARN certificate |
|---|---|
| Production (default) | The operator MUST enter or scan the peer's fingerprint obtained out of band; a click alone is refused |
| Development | A click is enough, except for a key below the minimum key policy; the node logs a warning on every start while this profile is on |

A key below the minimum key policy MUST be accepted only with the fingerprint, entered or scanned as under the Production profile, whatever the profile. The `Admin` service MUST refuse any other acceptance.

Every acceptance stores a pin and is logged at warning level.

### Management surfaces

Both surfaces are clients of the same `Admin` service, so every rule above (roles, MFA, signed audit, fingerprint check) applies to both.

| Side | Surface | Used by |
|---|---|---|
| External (EC/EMCPC, e.g. a site on shared hosting) | TypeScript command API in the client module, called from the site's own admin pages, scripts or workflows | Site developers and site admins |
| Local (LMCPC/LC) | Minimal web UI served by the connector on loopback only (`127.0.0.1` and `::1`), plus the same actions as CLI commands | The person running the home machine |

#### External side: TypeScript commands

```ts
import { BridgeAdmin } from "@mcpbridge/emcpc/admin";

// The site's own admin login supplies the operator and an MFA assertion.
const admin = await BridgeAdmin.open({ operator: session.operatorId, mfa: session.mfaAssertion });

// Connection approvals (IP prefixes) and trust warnings
await admin.approvals.list();                                   // pending prefixes and certificates
await admin.approvals.approve(id, { prefixLen: 56 });            // optional wider prefix for this node only
await admin.approvals.deny(id);
await admin.trust.accept(id, { typedFingerprint });             // production profile requires it
await admin.trust.reject(id);

// API keys and nodes
await admin.keys.list();
const k = await admin.keys.issue({ nodeId, scopes: ["connect", "publish", "subscribe"], validDays: 90 });
await admin.keys.revoke(keyId);
await admin.nodes.revoke(nodeId);                               // ends all its sessions

// Endpoints, sessions, fallback, audit
await admin.endpoints.list();                                   // online / offline per alias
await admin.sessions.list();
await admin.sessions.close(sessionAlias);
await admin.fallback.set("llm-main", { enabled: true, kind: "openai-compatible", baseUrl, apiKeyEnv: "CLOUD_LLM_KEY" });
await admin.audit.query({ since, events: ["approval", "key"] });

// Notifications for the site's admin UI
admin.on("approvalPending", notifyAdmins);
admin.on("trustWarning", notifyAdmins);
admin.on("endpointOffline", markEndpointOffline);
```

- Issuing a key returns the private key once, for transfer to the node; the bridge keeps only the public key.
- Read calls need the Auditor role; approvals need Approver; keys, nodes and fallback need Admin.
- Without a valid operator and MFA assertion every call fails with `UNAUTHENTICATED`, so site code that is not an admin page cannot manage the bridge.

#### Local side: minimal UI

Served by the connector on loopback only, at port 8765 on `127.0.0.1` and `::1` (or a Unix socket), never on the network; reaching it remotely means an SSH tunnel or the operator's own VPN. Login is a local operator password plus TOTP.

| Screen | Shows and does |
|---|---|
| Status | Connection state (from the state machine), bridge identity and channel names, endpoint online or offline, model load |
| Approvals | Trust warnings for the bridge or site certificate, with fingerprint entry; pending items the other side reported |
| Keys and certificates | This node's API keys and certificate, renewal dates, rotate now; the private CA when the home side runs it |
| Endpoints and models | Allowed models, tools, `maxConcurrent`, `maxQueue`, context and output caps, engine health |
| Logs | Filter the daily logs and SQLite events by time, session and event type; export |
| Settings | Bridge URL, limits, log retention, trust profile |

- Built as a small static page bundled with the connector: ASP.NET Core minimal API for the C# connector, Fastify for the Node connector.
- Every screen action calls the local `Admin` service; the CLI offers the same actions (`mcpbridge approvals list`, `mcpbridge keys rotate`, and so on) for headless machines.
- The UI is part of milestone M1 as CLI only and gains the web screens in M4, per the milestone plan; Status and Approvals screens can move into M1 if you want them earlier.

## Transport and framing

The bridge is a stateless router: each node holds one gRPC control call to the bridge, and each bridged session is its own gRPC bidirectional call, so HTTP/2 does the multiplexing and flow control. The bridge forwards sealed frames between matching session calls and buffers nothing beyond what is in flight; retransmit and resume belong to the endpoints.

### gRPC calls (primary binding)

| Call | Opened by | Per | Carries |
|---|---|---|---|
| `BridgeChannel.Control` | Every node, to the bridge | Connection | Hop handshake, whitelist, registration, `ListEndpoints`, session signalling, heartbeats |
| `BridgeChannel.Session` | EMCPC and LMCPC, to the bridge | Bridged session | Its own hop handshake, then the E2E handshake and sealed LEMs |

- Each call starts with its own hop Noise handshake (a few milliseconds), so a session call is authenticated without trusting the control call. Session tickets to skip this MAY come later.
- The bridge pairs two `Session` calls by the opaque `session_alias` it issued on the control call, then copies frames between them.
- If the other side is not connected, the bridge closes the call with `PEER_OFFLINE`; it never stores sealed frames for later.
- A bridge restart drops calls only; endpoints reconnect and resume (see Session flows), so the bridge can run as several instances behind one DNS name once approvals live in a shared store.

### WebSocket fallback

For HTTP/1.1-only hosts, one WebSocket connection carries the control stream and all session streams, multiplexed by `stream_id` with a per-stream credit window. This is the only place the protocol does its own multiplexing. Each binary WebSocket message is one `Frame`.

### Integrity and CRC

- Every frame after the hop handshake is Noise-encrypted with an authentication tag, so corruption and tampering on a hop are already detected. The frame-level CRC-32C is OPTIONAL and off by default.
- **Per message:** `payload_crc32c` over the full plaintext payload, and `request_crc32c` on responses, travel inside the sealed LEM header. The receiving endpoint MUST check them after decrypting and reassembling.
- End-to-end `seq`/`ack` live in the sealed header and drive retransmission after a resume.

### Compression

- Off by default for every sealed payload. An endpoint MAY enable it per endpoint id (for example bulk model output), and then MUST pad sealed chunks to 256-byte buckets.
- Algorithms: `ZSTD` (preferred), `GZIP`, `LZ4`, negotiated in the E2E identity messages.
- Receivers MUST enforce `max_message_bytes` on the decompressed size and `max_decompress_ratio` while decompressing.

### Multipart chunks

- A payload larger than `max_chunk_bytes` is split into chunks sharing a `message_id`, each sealed separately so they verify as they arrive.
- Chunks of different messages MAY interleave on a session, so a long model answer does not block a short tool call.
- Incomplete messages are discarded after `reassembly_timeout_ms` with `REASSEMBLY_TIMEOUT`.
- Engine token streams use many small STREAM_DELTA messages rather than one large chunked message.

### Keepalive

`Ping`/`Pong` on the control call every `heartbeat_interval_ms` (default 15 s); three misses close the connection. Heartbeats also renew the active-IP entry.

## End-to-end encryption (non-intercept)

On every session call, EMCPC and LMCPC run their own Noise XX handshake through the bridge and then exchange only Noise-sealed LEMs. The bridge sees ciphertext and an opaque alias; it cannot read, change, reorder or replay anything inside.

### Session handshake

1. EMCPC sends Noise message 1 on its session call; the bridge forwards it to the paired LMCPC call.
2. LMCPC and EMCPC complete the handshake with messages 2 and 3, which have empty payloads.
3. LMCPC sends its sealed identity message, with the `e2e` labels and its offered features: compression, max sizes, allowed kinds of input request.
4. EMCPC checks LMCPC's identity against its own trust policy (the bridge's word is never enough), and only then sends its own sealed identity message with the chosen features.
5. LMCPC checks EMCPC's identity, API key scope and the endpoint's `allowed_clients`, then sends `SessionAccepted`.

The per-session channel name is `EMCH-` plus 8 RFC 4648 Base32 characters (upper-case, unpadded) of the handshake hash.

### Sealed traffic

- Each LEM chunk is one Noise transport message (ChaCha20-Poly1305, 64-bit nonce counter per direction). A counter gap or repeat MUST close the session with `E2E_FAILED`.
- The visible envelope carries only `session_alias`, `message_id`, chunk index and count; these are also included in the sealed header and checked after decryption, so the bridge cannot move chunks between messages.
- Both sides MUST call Noise `Rekey()` every 2^20 messages or 1 GiB per direction, signalled inside the sealed stream.

### Libraries

Noise primitives (X25519, ChaCha20-Poly1305, SHA-256, HKDF) MUST come from maintained libraries, never hand-written; the handshake state machine that orchestrates them MAY be the project's own only while no suitable maintained library exists for that stack, and MUST be replaced once one does (suitable: runs the exact suite, exposes the handshake payloads and handshake hash, has a permissive license and passes the vectors below). In all cases, both stacks pass the shared Noise test vectors (the cacophony vectors plus our own identity vectors: the signed input bytes, and accept and reject signatures for each scheme, each stack verifying what the other signs) before interop testing. C#: `Noise.NET`, vendored at `src/dotnet/vendor/Noise/` and retargeted to `net10.0` (ADR 0015), over `libsodium`. Node: `@mcpbridge/vendor-noise`, an `XX`-only state machine at `src/node/vendor/noise/` over `@noble/curves`, `@noble/ciphers` and `@noble/hashes` (ADR 0016). The Node library MUST be proven against the C# library on the shared vectors before any interop claim. An external cryptographic review is REQUIRED before 1.0.

### What the bridge can and cannot see

| Bridge sees | Bridge cannot see or change |
|---|---|
| Hop identity of nodes connected to it, session alias, endpoint alias | End-to-end identities, MCP method, tool names, arguments, results |
| Chunk count, padded sizes, timing | Payload CRC, request CRC, seq/ack |
| Whether a session is open | Model prompts and output, LEM kind |

### Resume without connection mending

After an IP change the endpoint reconnects, repeats the hop handshake and whitelist, and opens a new session call with the same `session_alias`. Its first message is a sealed `Resume` under the existing session keys, carrying its last received `seq`. Only a holder of those keys can produce it, so a stolen alias is useless, and the bridge needs no state. The peer answers with its own `Resume` and both sides retransmit from the other's last `seq`. If either side no longer has the keys, the session is closed and MCP reconnects.

## MCP binding

To the EC, the EMCPC is just an MCP server; to the local MCP server or engine, the LC is just an MCP client. MCP JSON-RPC passes through unchanged. The binding follows MCP revision 2026-07-28, which has no protocol sessions and no `initialize` handshake ([ADR 0029](../adr/0029-mcp-binding-follows-revision-2026-07-28.md)).

### External side: how the EC connects

- **stdio:** the EC launches the EMCPC as a local MCP server process (the usual MCP client config entry), with the endpoint alias as an argument.
- **Streamable HTTP:** the EMCPC listens on localhost and serves MCP Streamable HTTP: one endpoint that takes POST. GET and DELETE get 405, there is no stream resumption, and `Mcp-Session-Id` and `Last-Event-ID` are ignored.
- **Authorization on Streamable HTTP** (decided by [ADR 0028](../adr/0028-mcp-side-uses-standard-mcp-authorization.md); not built yet): no open connection is trusted, from the same machine too. Authorization is REQUIRED, as the MCP authorization specification (revision 2026-07-28) describes it, so that any MCP client that follows it can connect.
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

### Local side: two kinds of LC

| LC kind | Talks to | What it does |
|---|---|---|
| MCP proxy | A local MCP server over stdio or Streamable HTTP, of the same MCP revision | Forwards JSON-RPC unchanged in both directions |
| Engine adapter | A privately hosted LLM engine, through its native or OpenAI-compatible HTTP API | Exposes the engine as MCP tools (for example `chat`, `generate`, `list_models`) and translates calls to the engine's HTTP API |

### Message mapping

Each LEM carries one JSON-RPC message. A batch MUST be refused.

| MCP message | LEM kind | Notes |
|---|---|---|
| Request (has `id` and `method`) | REQUEST | `message_id` new; MCP `id` stays inside the payload |
| Result or error, a result that asks for input included | RESPONSE | `correlation_id` = the request's `message_id`; carries `request_crc32c` |
| `notifications/progress` | STREAM_DELTA | Sent only when the request asked for progress. `correlation_id` = the request's `message_id`. Engine adapters send partial text this way |
| Any other notification | NOTIFICATION | One that belongs to a request, `subscriptions/listen` included, carries its `message_id` as `correlation_id` |
| Cancellation | CANCEL | The LC MUST abort the running engine or server call and send no result |

On Streamable HTTP, closing a request's response stream cancels it, and the EMCPC creates the cancellation notification that the CANCEL LEM carries. On stdio, `notifications/cancelled` cancels. The local side cancels as its own transport requires.

### Bridged sessions and requests (ADR 0029)

- MCP has no session here, and an open connection or a process MUST NOT be treated as a conversation. A bridged session is the bridge's own encrypted channel and holds no MCP state. State across requests travels as handles inside the messages, unchanged.
- The EMCPC keeps at most one bridged session for each caller and endpoint. The caller is the validated user (issuer and subject), or, where no user is validated, the local process that uses stdio or the in-process transport. A bridged session MUST NOT be shared between users.
- The first request opens it, and it carries many independent requests. It closes with `CloseSession` after `mcp_bridged_session_idle_seconds` (default 300, range 30 – 3 600) with no request in progress, when the caller's access is removed, or when the channel fails.
- A token's expiry ends and cancels that request's response, not the bridged session.
- `server/discover` passes through to the local side. A result cached for one caller MUST NOT be used for another.

### Minimum MCP support ([ADR 0029](../adr/0029-mcp-binding-follows-revision-2026-07-28.md))

The MCP revision, these features, their limits and what has been verified MUST come from the MCP profile, a JSON file (`plugins/mcp/`), and MUST NOT be fixed in code. The profile selects built-in behaviour only: it MUST NOT allow what this section refuses, load code or name a host, and an unknown field or a value outside its range MUST be refused. While its `conformance` is `unverified`, conformance with the revision MUST NOT be claimed.

The bridge adds no MCP capability of its own. `server/discover`, tools and other ordinary requests, progress, and `subscriptions/listen` (as an ordinary long request that ends with its token) pass through.

- A result MUST be accepted only as `complete`. A missing, unknown or other result type MUST be refused with an error in its place. The tasks extension is not supported.
- Towards a local server the MCP proxy is the sender. It MUST NOT change an id. It MUST answer with an error a request whose id or progress token matches one still unanswered.
- Mirrored parameter headers (`x-mcp-header`) are denied by default. They MUST be allowed only when a specific LLM needs them on its local client, by a signed operator decision for that client, endpoint, tool and parameter. Otherwise the connector side MUST leave the tool out of the list, refuse calls to it and log a warning. A list with tools left out MUST be marked `cacheScope` `private`. This does not meet, for unapproved tools, the MCP rule that an HTTP client supports these headers.
- A sensitive value MUST NOT be mirrored: a tool with a sensitive marked parameter MUST NOT be offered, whatever its approval. Names, types, values and encoding MUST be checked as the MCP specification says, lengths MUST be bounded, no inbound header MUST be copied onward, and mirrored values MUST NOT be logged.
- The bridge MUST cache no result. A copy kept only to deliver a result MUST be short-lived (`resume_window_seconds` for resending, otherwise `result_retention_seconds`, default 300, range 0 – 3 600), erased once delivery is acknowledged, returned only to the same caller while it has access, and never reused or indexed. The bridge offers no retrieval of saved results.
- Result content MUST NOT enter a node's logs or long-term storage, even with redacted payload logging on. No bridge component keeps a result beyond delivery or writes one to a user's storage. Saving a result is the task of the user's own application: the user chooses where and is responsible for its accessibility and permissions. Nothing in the bridge may read saved results, index them or serve from them; retrieval is possible only on the user's side.

### Input requests

An MCP server sends no requests. It asks for input (sampling, roots or elicitation) inside a result. In the minimum, no kind of input is allowed: the connector side MUST refuse every such result with an error in its place, whatever the client declared, and MUST refuse a request that carries input responses or `requestState`.

### Endpoint discovery

An EMCPC sends `ListEndpoints` on its control call; the bridge returns only endpoints whose `allowed_clients` include it, as opaque aliases plus a display label the LMCPC chose.

## Session flows

A session needs three phases: the LMCPC registers its endpoints, the EMCPC authenticates and opens a session to one endpoint, then LEMs flow both ways on that session's stream.

The bridge never learns the end-to-end identities: steps 12–15 run inside the session calls and the bridge only forwards their bytes. Each endpoint checks the other's certificate, API key and revocation itself in steps 13–14.

Two checks can pause this sequence: a WARN certificate holds the connection at the identity exchange (steps 2 to 3, or within step 8) until an operator decides, and a first-seen prefix holds it at step 6 or 9 in PENDING_APPROVAL. Step 11 also goes to the EMCPC, which then opens its own session call.

### Concept flow mapped to steps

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

### Local Client Event Poll (LCP)

- One gRPC bidirectional stream, `Subscribe`, replaces the earlier poll, subscribe and send calls: events flow down to the LC and replies and LC-initiated events flow up on the same stream.
- Transport is a Unix domain socket or Windows named pipe where LC and LMCPC share a machine (file permissions limit who connects, as an extra control and never as identity), otherwise TCP on loopback or a trusted LAN, with the listener off by default. Every LCP connection runs Noise XX inside the stream; TLS MAY run underneath as plumbing only. Both .NET and Node gRPC support Unix sockets.
- The LC authenticates as Local client authentication says. `LcpHello` travels encrypted in Noise message 3 and carries no channel credential. LMCPC MUST NOT send or accept an event before it has sent `LcpSession`.
- LMCPC decrypts and reassembles before this hop, which is accepted only from an LC that is authenticated as below, on the same host over a Unix socket or named pipe, or on a trusted LAN. Otherwise LMCPC refuses the LC. The LC then sees plain MCP JSON-RPC and checks `payload_crc32c`; `LcpAck` echoes it back.
- A reconnecting LC sends `resume_cursor` and, once authenticated, gets undelivered events replayed.
- An LLM adapter LC translates events to the engine's API (its native chat API, or an OpenAI-compatible `/v1/chat/completions`) and streams tokens back as `LEM_KIND_STREAM_DELTA`. It may call only engine URLs from its own config (SSRF guard). The engine address MUST be loopback or private network unless the operator opts that connection in to other addresses (off by default); cloud-metadata addresses MUST always be refused. Unencrypted HTTP MUST NOT leave the local network outside a development environment. The address MUST be checked when the connection opens, and redirects MUST NOT be followed. Compatibility with each client comes from an engine plugin selected by that connection.

### Local client authentication

> Decided by [ADR 0027](../adr/0027-local-client-channel-authentication-and-user-validation.md). It is not built yet. Enrolment and user grants MUST NOT ship before signed audit entries and sign-in with a second factor exist.

Two layers are kept apart. **Channel authentication** is always required, is proven by Noise, and says which enrolled client is on the connection. **User validation** is optional and says which person uses it. Bearer and shared-secret credentials MUST NOT authenticate a channel. A bearer user token MUST NOT open a connection, replace channel authentication or add a permission. A local client is not a node: it has no certificate and needs no IP approval.

#### Enrolment

- The LC MUST make its own X25519 static key pair. The private key never leaves it.
- An operator with the Admin role enrols the public key through the Admin interface, after comparing its fingerprint (SHA-256 of the 32 raw bytes) outside the request, and sets the client id, the allowed endpoints and the end of validity (at most 365 days). The decision is signed. There is no self-enrolment over the network.
- A client MAY have two valid keys at once. LMCPC stores public keys only, MUST refuse a low-order key, and keeps its own LCP static private key, used only for LCP, in the secret store.
- The LC receives its client id, the audience (`urn:mcpbridge:lcp:<deployment>:<node>`), the address and the LMCPC's LCP static public key. None is secret; all MUST arrive unchanged.

#### Handshake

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

#### Endpoint permissions

- Access is denied by default. A request for an endpoint outside the enrolment MUST refuse the whole authentication.
- Every later message MUST be checked against the granted endpoints, and an `LcpAck` MUST name an event delivered to that client.
- A resume cursor MUST replay only events of the same client and a granted endpoint, and for an endpoint that requires a user, of the same user.

#### Connection lifetime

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

#### User validation (optional)

- An endpoint MAY require a user. The LC then sends an OpenID Connect ID token (at most 16 KiB) in `LcpHello`, got from its identity provider by any OpenID Connect flow.
- LMCPC MUST read it only after the handshake has proven the client's key.
- Providers (issuer, expected audience, allowed algorithms) come only from LMCPC's managed list, changed only by a signed Admin decision. LMCPC MUST validate the token as OpenID Connect Core says, and MUST refuse `none` and every shared-secret algorithm.
- Provider keys MUST be fetched only over HTTPS from the configured issuer, with no redirects, with size and time limits, and refetches caused by unknown key names MUST be rate limited. Without a usable key the check MUST fail.
- An operator grants a user, named by issuer and subject, to endpoints through the Admin interface. For such an endpoint both the client and the user MUST be allowed.
- The token MUST NOT be stored, logged or sent onward.

### Reverse direction

The same session carries replies and notifications back to the EC, subject to the default-deny rule for input requests under MCP binding.

### Reconnect when an IP changes

1. The endpoint's connection drops or misses three heartbeats; the bridge closes the paired session call with `PEER_OFFLINE`, and both endpoints keep their session keys for `resume_window_seconds`.
2. The endpoint reconnects from its new address, repeats the hop handshake and `WhitelistRequest`. A new prefix waits in PENDING_APPROVAL; an approved one is active at once.
3. It opens a new session call with the same `session_alias` and sends a sealed `Resume` with its last received `seq`.
4. The peer checks it, answers with its own `Resume`, and both retransmit from the other's last `seq`. If the window expired, the session closes, requests in progress fail, and the client sends them again as new requests.

## Message definitions (.proto)

All messages live in one proto3 package, `mcpbridge.v1`, generated for C# with Google.Protobuf and for Node with protobuf-es. There are three layers: `Frame` on the wire, `HopMessage` encrypted per hop, and `E2eMessage` sealed end to end. MCP JSON-RPC stays as bytes inside `Lem``Chunk.data`, so the bridge never needs to understand tool schemas.

### C# bindings (EMCPB, EMCPC, and .NET local side)

- Target .NET 10 LTS or later, per ADR-0026.
- Codegen: `Grpc.Tools` with `<Protobuf Include="mcpbridge.proto" GrpcServices="Both" />`.
- gRPC: `Grpc.AspNetCore` on the listener (Kestrel, HTTP/2, TLS 1.3 server certificate only), `Grpc.Net.Client` on the dialer. Node identity is not taken from TLS.
- Noise: `Noise.NET` (vendored, ADR 0015) for `Noise_XX_25519_ChaChaPoly_SHA256`; Ed25519 signatures via `NSec.Cryptography`.
- WebSocket fallback: ASP.NET Core WebSockets on the listener, `ClientWebSocket` on the dialer.
- CRC-32C: `System.IO.Hashing.Crc32` is CRC-32 (IEEE), not Castagnoli, so use a CRC-32C package or `Sse42.Crc32`.
- Compression: `ZstdSharp`, `System.IO.Compression` (GZIP), `K4os.Compression.LZ4`.
- Storage and logs: `Microsoft.Data.Sqlite`; Serilog file sink; OpenTelemetry .NET SDK.
- Packaging: self-contained build running as a Windows service or systemd unit.

### TypeScript / Node bindings (LMCPC and LC on non-.NET hosts)

The wire format is language-neutral, so an LMCPC or LC written in TypeScript on Node interoperates with C# EMCPB and EMCPC unchanged.

- Target Node 22 LTS or later, ESM, per ADR-0013.
- Codegen: `@bufbuild/protobuf` with `protoc-gen-es`; gRPC with `@grpc/grpc-js`.
- TLS: server certificate only; node identity comes from the Noise handshake, so a shared host's reverse proxy can terminate TLS without breaking anything.
- Noise: `@mcpbridge/vendor-noise` (vendored, ADR 0016) over `@noble/*`; Ed25519 via `@noble/curves`, verified strictly (not its default settings). Proven against the C# side on the shared test vectors before any interop claim.
- WebSocket fallback for HTTP/1.1-only shared hosts: `ws` over `https`.
- CRC-32C: `@node-rs/crc32` (`crc32c`), with a pure-JS fallback where native modules are blocked.
- Compression: `node:zlib` (GZIP, ZSTD where available), `lz4-napi`.
- Storage and logs: `better-sqlite3`, `node:sqlite` or WASM `sql.js`; `pino` with `pino-roll`; OpenTelemetry JS SDK.
- Packaging: one npm package per role (`@mcpbridge/lmcpc`, `@mcpbridge/emcpc`, `@mcpbridge/lc-llm-engine`).

```protobuf
syntax = "proto3";

package mcpbridge.v1;

option csharp_namespace = "McpBridge.Protocol.V1";

import "google/protobuf/timestamp.proto";

// ============ Bridge service (gRPC primary binding) ============
// Control: one call per node connection. Session: one call per bridged session.
// WebSocket fallback: one connection, Frames multiplexed by stream_id.

service BridgeChannel {
  rpc Control(stream Frame) returns (stream Frame);
  rpc Session(stream Frame) returns (stream Frame);
}

// Wire unit on every call. Before the hop handshake completes, `noise`
// carries handshake messages; afterwards `sealed` carries an encrypted
// HopMessage (Noise transport message).
message Frame {
  uint32 stream_id = 1;            // WebSocket fallback only; 0 on gRPC
  oneof body {
    bytes noise = 2;               // Noise XX handshake message 1, 2 or 3
    bytes sealed = 3;              // Noise transport ciphertext of HopMessage
  }
  optional uint32 crc32c = 4;      // OPTIONAL, off by default
  reserved 5 to 15;
}

// A node's identity, sent encrypted after the Noise handshake has ended, responder
// first (ADR 0030): HopMessage.identity on a hop, E2eMessage.identity end to end.
// It carries no user token and no user claim.
message IdentityPayload {
  uint32 protocol_version = 1;
  repeated string features = 2;     // e.g. "compress.zstd", "reverse.sampling"
  repeated bytes cert_chain_der = 3;
  // By the certificate key: sig(label || final handshake hash), where label is
  // "mcpbridge/v1/<hop|e2e>/<initiator|responder>/cert" for the signer's own role.
  bytes cert_signature = 4;
  string api_key_id = 5;
  bytes api_key_signature = 6;     // by the API key; the label ends in "/apikey"
  TransportLimits limits = 7;
  reserved 8 to 15;
}

// ============ Hop messages (node <-> bridge, after hop handshake) ============

message HopMessage {
  oneof kind {
    HandshakeResult handshake_result = 1;
    WhitelistRequest whitelist_request = 2;
    WhitelistResult whitelist_result = 3;
    Register register = 4;
    RegisterAck register_ack = 5;
    ListEndpoints list_endpoints = 6;
    EndpointList endpoint_list = 7;
    OpenSession open_session = 8;
    SessionReady session_ready = 9;
    CloseSession close_session = 10;
    bytes e2e = 11;                // Session call only: opaque E2E bytes, forwarded as-is
    Ping ping = 12;
    Pong pong = 13;
    Error error = 14;
    IdentityPayload identity = 15; // before any other kind on a hop
  }
  reserved 16 to 31;
}

enum TrustLevel {
  TRUST_LEVEL_UNSPECIFIED = 0;
  TRUST_LEVEL_PINNED = 1;
  TRUST_LEVEL_CA_TRUSTED = 2;
  TRUST_LEVEL_PRIVATE_CA = 3;
  TRUST_LEVEL_WARN = 4;
  TRUST_LEVEL_REJECT = 5;
}

enum TrustReason {
  TRUST_REASON_UNSPECIFIED = 0;
  TRUST_REASON_SELF_SIGNED = 1;
  TRUST_REASON_UNKNOWN_CA = 2;
  TRUST_REASON_EXPIRES_SOON = 3;
  TRUST_REASON_WEAK_KEY = 4;
  TRUST_REASON_PIN_ROTATED = 5;
}

message HandshakeResult {          // bridge -> node, only after both identities pass
  TrustLevel peer_trust = 1;        // how the bridge rated this node
  repeated TrustReason reasons = 2;
  repeated string scopes = 3;
  repeated string features = 4;     // agreed set
  TransportLimits limits = 5;       // effective = min of both
}

message TransportLimits {
  uint32 max_frame_bytes = 1;
  uint32 max_chunk_bytes = 2;
  uint64 max_message_bytes = 3;
  uint32 max_sessions = 4;
  uint32 reassembly_timeout_ms = 5;
  uint32 heartbeat_interval_ms = 6;
  uint32 max_messages_per_second = 7;
  uint32 max_decompress_ratio = 8;
  uint32 resume_window_seconds = 9;
}

enum IpFamily {
  IP_FAMILY_UNSPECIFIED = 0;
  IP_FAMILY_V4 = 1;
  IP_FAMILY_V6 = 2;
}

message IpAddress {
  IpFamily family = 1;
  bytes addr = 2;                   // 4 or 16 bytes
  uint32 prefix_len = 3;            // default 32 / 64
}

message WhitelistRequest {
  IpAddress claimed = 1;
  string reason = 2;                // shown to the approver
}

enum WhitelistStatus {
  WHITELIST_STATUS_UNSPECIFIED = 0;
  WHITELIST_STATUS_ACTIVE = 1;
  WHITELIST_STATUS_PENDING_APPROVAL = 2;
  WHITELIST_STATUS_DENIED = 3;
}

message WhitelistResult {
  WhitelistStatus status = 1;
  IpAddress observed = 2;
  google.protobuf.Timestamp active_until = 3;
  google.protobuf.Timestamp approval_expires_at = 4;
}

message Endpoint {
  string endpoint_id = 1;           // private to the LMCPC
  string display_label = 2;
  string kind = 3;                  // "mcp-proxy", "llm-engine"
  repeated string allowed_clients = 4;
}

message Register { repeated Endpoint endpoints = 1; }
message RegisterAck {
  map<string, string> aliases = 1;  // endpoint_id -> opaque alias
  bool held_for_approval = 2;       // mode A: LMCPC not yet approved
}

message ListEndpoints {}
message EndpointList {
  repeated EndpointRef endpoints = 1;
}
message EndpointRef {
  string alias = 1;
  string display_label = 2;
  string kind = 3;
}

message OpenSession {               // EMCPC -> bridge on Control
  string endpoint_alias = 1;
}

message SessionReady {              // bridge -> both ends on Control
  string session_alias = 1;         // both ends open Session calls with this
}

message CloseSession {
  string session_alias = 1;
  ErrorCode reason = 2;
}

// ============ End-to-end messages (inside HopMessage.e2e) ============
// First 3 messages: Noise XX handshake between EMCPC and LMCPC.
// Then each Noise transport message decrypts to one E2eMessage.

message E2eMessage {
  oneof kind {
    SessionAccepted accepted = 1;
    Resume resume = 2;
    LemChunk lem = 3;
    Rekey rekey = 4;
    Ack ack = 5;
    IdentityPayload identity = 6;  // before any other kind end to end
  }
  reserved 7 to 15;
}

message SessionAccepted {
  string channel_name = 1;          // "EMCH-" + 8 RFC 4648 Base32 chars (upper-case, unpadded) of handshake hash
  repeated string features = 2;
}

message Resume { uint64 last_received_seq = 1; }
message Rekey {}                    // both sides call Noise Rekey() after this
message Ack { uint64 seq = 1; }

enum LemKind {
  LEM_KIND_UNSPECIFIED = 0;
  LEM_KIND_REQUEST = 1;
  LEM_KIND_RESPONSE = 2;
  LEM_KIND_NOTIFICATION = 3;
  LEM_KIND_STREAM_DELTA = 4;        // notifications/progress
  LEM_KIND_CANCEL = 5;              // notifications/cancelled, or a closed response stream
}

message LemChunk {
  uint64 seq = 1;                   // end-to-end, per direction
  string message_id = 2;
  uint32 chunk_index = 3;
  uint32 chunk_count = 4;
  bool compressed = 5;
  bytes data = 6;
  LemHeader header = 7;             // last chunk only
  bytes padding = 15;
}

message LemHeader {
  LemKind kind = 1;
  string correlation_id = 2;        // the request that a reply or its notification belongs to
  uint32 payload_crc32c = 3;        // full plaintext, uncompressed
  uint32 request_crc32c = 4;        // responses only
  string content_type = 5;          // default "application/mcp+json"
  google.protobuf.Timestamp created_at = 6;
  uint32 ttl_ms = 7;
}

// ============ Common ============

message Ping { uint64 nonce = 1; }
message Pong { uint64 nonce = 1; }

enum ErrorCode {
  ERROR_CODE_UNSPECIFIED = 0;
  ERROR_CODE_UNAUTHENTICATED = 1;
  ERROR_CODE_CERT_INVALID = 2;
  ERROR_CODE_TRUST_PENDING = 3;
  ERROR_CODE_IP_PENDING_APPROVAL = 4;
  ERROR_CODE_IP_DENIED = 5;
  ERROR_CODE_UNSUPPORTED_VERSION = 6;
  ERROR_CODE_PEER_OFFLINE = 7;
  ERROR_CODE_E2E_FAILED = 8;
  ERROR_CODE_RESUME_REJECTED = 9;
  ERROR_CODE_ENDPOINT_UNKNOWN = 10;
  ERROR_CODE_RATE_LIMITED = 11;
  ERROR_CODE_MESSAGE_TOO_LARGE = 12;
  ERROR_CODE_DECOMPRESS_LIMIT = 13;
  ERROR_CODE_REASSEMBLY_TIMEOUT = 14;
  ERROR_CODE_CRC_MISMATCH = 15;
  ERROR_CODE_INTERNAL = 16;
}

message Error {
  ErrorCode code = 1;
  string message = 2;
  bool fatal = 3;
  uint32 retry_after_ms = 4;
}

// ============ Local Client Event Poll (LMCPC <-> LC) ============
// gRPC over a Unix socket / named pipe, or TCP on a trusted LAN. Noise XX runs inside the stream
// and is the only channel authentication; TLS, if present, is plumbing (ADR 0027).

service LocalClientEventPoll {
  rpc Subscribe(stream LcpUp) returns (stream LcpDown);
}

message LcpUp {
  reserved 1 to 3;
  reserved "hello", "send", "ack";
  oneof kind {
    bytes noise = 4;                 // Noise XX message 1 (empty payload) or 3 (payload: LcpHello)
    bytes sealed = 5;                // Noise transport ciphertext of LcpClientMessage
  }
}

message LcpDown {
  reserved 1 to 3;
  reserved "event", "ack", "error";
  oneof kind {
    bytes noise = 4;                 // Noise XX message 2 (empty payload)
    bytes sealed = 5;                // Noise transport ciphertext of LcpServerMessage
    Error handshake_error = 6;       // only if the handshake itself fails; ignored afterwards
  }
}

message LcpClientMessage {           // sealed; only after LcpSession has arrived
  oneof kind {
    LcpEvent send = 1;
    LcpAck ack = 2;
  }
  reserved 3 to 15;
}

message LcpServerMessage {           // sealed
  oneof kind {
    LcpSession session = 1;          // first; no event may be sent before it
    LcpEvent event = 2;
    LcpAck ack = 3;
    Error error = 4;
  }
  reserved 5 to 15;
}

message LcpHello {                   // payload of Noise message 3
  reserved 2;
  reserved "local_token";
  string lc_id = 1;                  // must match the enrolment of the client's static key
  repeated string endpoint_ids = 3;
  string resume_cursor = 4;
  uint32 protocol_version = 5;
  uint32 max_lifetime_seconds = 6;   // optional; can only shorten the connection
  string user_id_token = 7;          // optional OpenID Connect ID token: validates a user only
  reserved 8 to 15;
}

message LcpSession {
  google.protobuf.Timestamp expires_at = 1;  // set by LMCPC; the stream closes then
  repeated string endpoint_ids = 2;          // granted endpoints
  reserved 3 to 15;
}

// Large payloads are streamed to the LC in chunks, not reassembled in memory.
// Each sealed message must fit one Noise message (65535 bytes).
message LcpEvent {
  string session_alias = 1;
  string message_id = 2;
  uint32 chunk_index = 3;
  uint32 chunk_count = 4;
  LemHeader header = 5;             // last chunk only
  bytes data = 6;                   // decrypted, decompressed
  string cursor = 7;
}

message LcpAck {
  string message_id = 1;
  uint32 payload_crc32c = 2;
}

// ============ Admin (Operator plane) ============
// Separate listener; Unix socket / named pipe / 127.0.0.1 by default.

service Admin {
  rpc ListPending(ListPendingRequest) returns (ListPendingResponse);
  rpc Decide(Decision) returns (DecisionAck);
  rpc EnrollLocalClient(EnrollLocalClientRequest) returns (EnrollLocalClientResponse);
  rpc ListLocalClients(ListLocalClientsRequest) returns (ListLocalClientsResponse);
  rpc RevokeLocalClient(RevokeLocalClientRequest) returns (DecisionAck);
  rpc SetLocalUserAccess(SetLocalUserAccessRequest) returns (DecisionAck);
}

message ListPendingRequest {}
message ListPendingResponse { repeated PendingItem items = 1; }

message PendingItem {
  string item_id = 1;
  oneof kind {
    IpAddress ip_prefix = 2;
    bytes cert_fingerprint = 3;
  }
  string node_id = 4;
  repeated TrustReason reasons = 5;
  google.protobuf.Timestamp first_seen = 6;
}

message Decision {
  string item_id = 1;
  bool approve = 2;
  bytes typed_fingerprint = 3;      // production profile, trust warnings
  bytes operator_signature = 4;
}

message DecisionAck { bool recorded = 1; }

// ---------- Local client enrolment and user access (ADR 0027) ----------

message EnrollLocalClientRequest {   // a new client, or a second key for rotation
  string lc_id = 1;
  string client_name = 2;
  bytes noise_public_key = 3;        // 32-byte X25519 static public key; never a private key
  repeated string endpoint_ids = 4;
  google.protobuf.Timestamp valid_until = 5;
  bytes operator_signature = 6;
  reserved 7 to 15;
}

message EnrollLocalClientResponse {  // with lc_id and the address: the enrolment bundle, no secret
  string key_id = 1;                 // base64url SHA-256 of the 32 raw public key bytes
  string audience = 2;               // part of the Noise prologue
  bytes server_noise_public_key = 3; // the LMCPC's LCP static public key, which the LC pins
  reserved 4 to 15;
}

message ListLocalClientsRequest {}
message ListLocalClientsResponse { repeated LocalClient clients = 1; }

message LocalClient {
  string lc_id = 1;
  string client_name = 2;
  repeated LocalClientKey keys = 3;
  repeated string endpoint_ids = 4;
  reserved 5 to 15;
}

message LocalClientKey {
  string key_id = 1;
  google.protobuf.Timestamp valid_until = 2;
  google.protobuf.Timestamp revoked_at = 3;
}

message RevokeLocalClientRequest {
  string lc_id = 1;
  string key_id = 2;                 // empty: every key of the client
  bytes operator_signature = 3;
  reserved 4 to 15;
}

message SetLocalUserAccessRequest {
  string issuer = 1;                 // must be a provider in LMCPC's own configuration
  string subject = 2;
  repeated string endpoint_ids = 3;  // empty: remove the user's access
  bytes operator_signature = 4;
  reserved 5 to 15;
}
```

## Logging and storage

Every node logs all protocol events to daily JSON-lines files capped at 5 MB, and keeps configuration plus a long-term copy of the logs in a local SQLite database. Payloads are never logged by the bridge, which cannot read them; endpoints log payload metadata only, unless an operator turns on redacted payload logging locally.

Logs are diagnostic data. Request content, prompts included, never enters long-term logs. Result content is never written to a node's logs or long-term storage, even with redacted payload logging on. No bridge component keeps a result beyond delivery; saving one is the task of the user's own application (see Minimum MCP support, ADR 0029).

Optional redacted payload logging is off unless the user requires it. What it records MUST be erased after `payload_log_retention_days` (default 29, which the user can set up to 90), from log files, the database and backups alike. Payload content MUST be kept apart from the chained log line, which holds only a keyed hash of it, so that erasing it leaves the chain whole. Result content is not recorded.

> Proposed by [ADR 0034](../adr/0034-ip-pseudonymisation-keeps-the-log-chain-verifiable.md), not yet accepted. It changes the `ip` field and `prev_hash` bullets under Daily log files, the retention bullet under SQLite and the `ip_approvals` row. If it is not accepted, those four revert to ADR 0008 as it stood.

IP addresses are kept apart from the chained log line in the same way. A line carries `ip_ref`, a keyed hash of the address (of the prefix, for an event about an approval), and `prev_hash` covers it. The clear address is stored beside the line in its own `ip` field, outside what `prev_hash` covers, and is erased from the database after 30 days. `ip_ref` stays, so the chain stays verifiable for the whole retention. The key of `ip_ref` MUST come from the OS secret store and MUST differ from the chain key. A signed audit entry for an approval names the prefix by `ip_ref` and its length, so erasing the clear prefix does not break the signature **[ASSUMPTION]**.

### Daily log files

- One file per day, `mcpbridge-<node_id>-YYYYMMDD-NNN.jsonl`. When a file reaches 5 MB it rolls to the next `NNN` the same day.
- Days roll at 00:00 UTC, rather than local time, so nodes in different zones line up.
- One JSON object per line: `ts`, `level`, `event`, `node_id`, `peer_node_id`, `session_id`, `channel_name`, `ip_ref`, `code`, `detail`, `prev_hash`, and `ip`, the clear address, which `prev_hash` does not cover.
- `prev_hash` is an HMAC-SHA256 of the previous line without its `ip` field, keyed with a secret from the OS secret store, and a signed daily checkpoint is sent to the peer node, so edits cannot be hidden by recomputing the chain.
- Closed files are imported into SQLite, then kept on disk for `log_file_retention_days` (default 14) and deleted.

### Events logged (all of them)

| Group | Events |
|---|---|
| Connection | listen start/stop, dial, TLS up, binding used (gRPC or WebSocket), heartbeat lost, disconnect |
| Trust | cert trust level, warning shown, warning accepted or rejected, held check refused for a limit, pin stored, pin rotated, revocation check |
| Auth | challenge sent, proof OK, proof failed, bearer credential refused, key rotated |
| Local client | enrolled, revoked, user access changed, handshake OK, handshake failed, access refused, user check failed, taken over by a new stream, session expired, closed by revocation |
| MCP side | token refused, origin refused, preflight refused, mirrored header refused, tool left out, delivery copy expired, waiting request expired, user access changed, session refused for another user, stream ended at token expiry, rate limited |
| Whitelist | request, pending approval, approved, denied, active, expired |
| Session | open, E2E agreed, accepted, rekey, resume OK, resume rejected, close |
| Transport | CRC mismatch, Nack, retransmit, reassembly timeout, rate limited, decompress limit |
| LEM (metadata) | message id, kind (endpoints only), size, chunk count, latency, result code |
| Admin | config change, endpoint registered, operator login, approval decisions |

### SQLite: config store and long-term logs

One database file per node, opened in WAL mode so the log writer and readers do not block each other.

| Table | Holds |
|---|---|
| `config` | Key/value settings, including transport limits and binding choice |
| `nodes` | Known peers: node id, role, current pin, next pin, trust level |
| `api_keys` | Key ids, public keys, scopes, valid from/until; no secrets |
| `endpoints` | Registered endpoints and `allowed_clients` |
| `ip_approvals` | Node id, address prefix, status, approved by, approved at, expires at. The clear prefix stays while the approval is pending or approved, and is erased 30 days after it is denied, expired or revoked **[ASSUMPTION]** |
| `sessions` | Session id, channel name, peers, opened, closed, close reason |
| `events` | Every log line imported from the daily files, indexed by time, node, session and event |
| `audit_chain` | Last `prev_hash` per day, to verify the chain after import |

- Long-term retention: `log_db_retention_days` (default 365), pruned daily. The clear `ip` of an event is erased after 30 days and `ip_ref` stays, so the chain still verifies. The database has a schema version table with forward-only migrations, a single writer process, and nightly VACUUM INTO backups.
- Verifiers store only public keys. A node's own private keys (Noise static, certificate, API key) live in DPAPI on Windows, the OS keychain, or a key file readable only by the service account elsewhere, never in SQLite.
- C#: `Microsoft.Data.Sqlite`; logs with Serilog `File` sink (`rollingInterval: Day`, `fileSizeLimitBytes: 5242880`, `rollOnFileSizeLimit: true`).
- Node: `better-sqlite3`, or the built-in `node:sqlite` on Node 22.5 and later; logs with `pino` plus `pino-roll` (`frequency: 'daily'`, `size: '5m'`).
- Shared hosts often block native modules, so the Node build falls back to `node:sqlite` or the WebAssembly `sql.js`, and to files only if neither is available.

| Setting | Default |
|---|---|
| log_max_file_bytes | 5 MB |
| log_roll_interval | daily |
| log_file_retention_days | 14 |
| log_db_retention_days | 365 |
| payload_log_retention_days | 29 |
| log_level | info (all protocol events are info or higher) |
| log_payloads | off; redacted, endpoint-only when on |

## Security review: CVE and OWASP cases

The design was checked against the OWASP API Security Top 10 (2023), the OWASP Top 10 for LLM Applications (2025), and CVE classes that hit gRPC, HTTP/2 and Protobuf stacks. CVE ids below are from memory and should be checked against current advisories before release.

| Case | Risk to this protocol | Mitigation in the spec |
|---|---|---|
| API2 Broken Authentication | Stolen or replayed API key | Asymmetric API key signs the final Noise handshake hash; no shared secrets stored; no bearer keys |
| API2 Broken Authentication, identity proofs | A proof reflected to its sender, one key passing two factors, or a signature accepted without a private key | The signed input names the leg, the signer's role and the factor; the two keys differ; strict Ed25519 verification and no low-order keys (Handshake) |
| API2 Broken Authentication, local clients | A copied, replayed or relayed local credential | No stored token: Noise XX proves the enrolled static key with fresh keys on every connection, the LC pins the connector's static key, and the connection expires (Local client authentication) |
| API2 / API8, the MCP side | Any local program or a web page uses the EMCPC's HTTP listener to reach a remote endpoint | MCP authorization on every request, audience-checked tokens, `Origin` validation, loopback by default (External side). A stolen token works until it expires |
| API1 / API5 Broken object or function authorization | An EMCPC opens a session to an endpoint it should not reach | `allowed_clients` per endpoint, checked by the bridge *and* again by the LMCPC |
| API4 Unrestricted resource consumption; LLM10 Unbounded consumption | Floods of sessions, huge messages, long model runs | Configurable limits, per-node rate limit, decompressed-size and ratio caps, per-stream credit |
| API7 SSRF | An LC adapter is tricked into calling internal URLs | LC calls only the engine URLs in its own config; no URL comes from the payload; loopback or private-network addresses unless a connection opts in, never cloud metadata, no plain HTTP beyond the local network outside development, checked at connect time, with no redirects |
| API8 Security misconfiguration | Trust warnings clicked through, insecure flags left on | Warnings need an operator decision and are logged; insecure flags print a warning on every start |
| Man in the middle, including a curious bridge | Reading or changing MCP traffic | Noise XX on every hop and end to end, certificates pinned; the bridge sees aliases and sizes only |
| Session hijack ("connection mending") | Taking over a session after an IP change | Sealed `Resume` under the session's Noise keys; the bridge holds no session state to steal |
| Replay and reorder | Re-sending an old tool call or reordering chunks | Noise nonce counters; message and chunk ids re-checked inside the sealed header |
| Compression oracles (CRIME, BREACH) | Guessing secrets from compressed length | Compression off by default for all sealed payloads; padding when enabled |
| Decompression bombs | Memory exhaustion | Size and ratio caps checked while decompressing |
| HTTP/2 Rapid Reset (CVE-2023-44487) and CONTINUATION floods (2024) | Denial of service on gRPC listeners | Patched runtimes only (.NET and Node security releases), a cap on concurrent streams and resets per second |
| Protobuf parser DoS (for example CVE-2022-3171 in protobuf-java) | Crafted nested messages exhaust CPU or memory | `max_frame_bytes` checked before parsing, recursion limit, current Google.Protobuf and protobuf-es versions |
| LLM01 Prompt injection; LLM06 Excessive agency | Tool output or remote text steers a local model into calling tools | Out of the bridge's reach by design; the LMCPC enforces a per-endpoint tool allowlist and can require user confirmation for marked tools |
| LLM02 Sensitive information disclosure | Prompts or outputs leak through the relay | E2E encryption; the bridge logs metadata only, never payloads |
| Downgrade | Forcing a weaker cipher or version | One fixed Noise protocol name. Features travel encrypted and authenticated by Noise, on a stream whose identity the signatures bind to that handshake; the signatures do not cover them |

## Conformance and milestones

The key words MUST, MUST NOT, REQUIRED, SHOULD, SHOULD NOT, RECOMMENDED, MAY and OPTIONAL in this spec are to be read as described in RFC 2119 and RFC 8174. A node conforms when it passes the shared test vectors and the interop matrix for its role.

### Node states

A node MUST NOT open or accept sessions in any state other than Active. Each session additionally runs its own E2E handshake before it carries LEMs.

### Error codes and required actions

| Code | Scope | Fatal | The receiving node MUST |
|---|---|---|---|
| `UNAUTHENTICATED` | Connection | Yes | Close; log; back off 1 s doubling to 5 min |
| `CERT_INVALID` | Connection | Yes | Close; log; do not retry until config or certificate changes |
| `TRUST_PENDING` | Connection | No | Show warning to operator; wait up to 60 s, then close and retry later |
| `IP_PENDING_APPROVAL` | Connection | No | Show pending state; retry every 30 s up to the approval TTL |
| `IP_DENIED` | Connection | Yes | Close; do not retry from this prefix until an operator changes it |
| `UNSUPPORTED_VERSION` | Connection | Yes | Close; report the versions and features both sides offered |
| `PEER_OFFLINE` | Session | Yes | Keep session keys; retry resume with backoff for `resume_window_seconds` |
| `E2E_FAILED` | Session | Yes | Drop session keys; fail requests in progress; log as security event |
| `RESUME_REJECTED` | Session | Yes | Drop session keys; fail requests in progress; the client sends them again |
| `ENDPOINT_UNKNOWN` | Session | Yes | Refresh `ListEndpoints`; surface to the EC |
| `RATE_LIMITED` | Message | No | Back off per `retry_after_ms` |
| `MESSAGE_TOO_LARGE`, `DECOMPRESS_LIMIT` | Message | No | Drop the message; return an MCP error for that request |
| `REASSEMBLY_TIMEOUT` | Message | No | Drop partial chunks; retransmit from last acked `seq` |
| `CRC_MISMATCH` | Message | No | Drop the message; request retransmission once, then return an MCP error |
| `INTERNAL` | Any | Depends | Log with correlation id; close session if fatal |

### Milestones

1. **M1, core path:** mode A only; C# bridge, LMCPC and EMCPC; gRPC binding; Noise handshake; one LLM engine adapter; SQLite config and daily logs; approvals by CLI.
2. **M2, Node parity:** Node LMCPC, LC and EMCPC passing the shared vectors; CI interop matrix C# ↔ Node for every role.
3. **M3, shared hosting:** WebSocket binding and mode B, if the spike passes.
4. **M4, hardening and 1.0:** mode C, admin UI with MFA, fuzzing of every parser, chaos tests for IP change and resume, external cryptographic review.

### Test and release requirements

- Shared test vectors (Noise handshakes with fixed keys, identity payloads, sealed chunked messages with known CRCs) live in the repository beside the .proto.
- Parsers MUST be fuzzed (SharpFuzz for C#, Jazzer.js for Node) from M2 onward.
- Dependencies are pinned, an SBOM is published per release, and the CVE table above is re-checked each release.
- Metrics and traces use OpenTelemetry: sessions open, handshake failures, approvals pending, CRC errors, latency per hop; trace ids derive from the session alias, never from payloads.

## Limits, errors and open questions

### Configurable transport limits

Each side advertises its limits in `Hello`; the effective value is the smaller of the two. Operators set them per node in config (for C#, `appsettings.json` section `McpBridge:Limits`; for Node, a JSON or env file).

| Limit | Default | Range | Notes |
|---|---|---|---|
| max_frame_bytes | 1 MiB | 16 KiB – 16 MiB | Header + frame + CRC |
| max_chunk_bytes | 256 KiB | 4 KiB – max_frame_bytes | Payload bytes per LEM chunk |
| max_message_bytes | 64 MiB | up to 4 GiB | Reassembled LEM payload |
| max_streams | 256 | 1 – 65 535 | Concurrent sessions per channel |
| initial_window_bytes | 4 MiB | 64 KiB – 64 MiB | Per-stream flow-control credit |
| reassembly_timeout_ms | 30 000 | 1 000 – 600 000 | Drop incomplete chunked messages |
| heartbeat_interval_ms | 15 000 | 1 000 – 120 000 | Also renews IP whitelist |
| compress_min_bytes | 1 024 | 0 – max_chunk_bytes | Smaller payloads sent raw |
| max_messages_per_second | 500 | 1 – 100 000 | Per node, rate limit |
| whitelist_ttl_seconds | 300 | 30 – 86 400 | Active-IP entry lifetime |
| approval_ttl_days | 30 | 1 – 365 | Operator approval of an address prefix |
| max_decompress_ratio | 100 | 2 – 1 000 | Decompression bomb guard |
| rekey_after_messages | 1 048 576 | 1 024 – 2^32 | E2E key rotation (also after 1 GiB) |
| resume_window_seconds | 300 | 0 – 3 600 | How long endpoints keep session keys for a resume |
| max_pending_per_prefix / total | 4 / 256 | 1 – 1 024 | Connections waiting for approval |

All defaults are starting points for local LLM traffic; tune them against real model response sizes. Streaming responses vary widely in size, so `max_chunk_bytes` and `max_message_bytes` MUST also stay within the actual host's capability and stack limits, not just typical response size: a Node.js process's heap and `Buffer` ceiling, a .NET process's GC behaviour and its gRPC/Kestrel message-size settings, and tighter still on constrained shared hosting.

### Error handling

- MCP-level errors stay inside the JSON-RPC payload; the bridge never rewrites them.
- Every protocol error code, whether it is fatal, and what the receiving node must do are listed in the table under Conformance and milestones.

### Open questions

None.
