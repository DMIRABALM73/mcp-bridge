# Feature spec: Trust handshake: Noise XX, certificates and API keys

Feature: `001-trust-handshake` · Status: Draft · Milestone: M1 (C#), M2 (Node) · Owner: David · Created: 2026-11-25
Bounded contexts: Trust, Channel · Protocol: [mcpbridge-protocol-v0.3](../../docs/protocol/mcpbridge-protocol-v0.3.md)

## Summary

Every hop (node to bridge) and every bridged session (EMCPC to LMCPC) proves identity inside one Noise XX handshake. The peer is accepted only if its certificate passes the trust policy and it proves its asymmetric API key over the handshake hash. This feature covers factors 1 and 2; factor 3 (IP approval) is feature 002.

## Clarifications

### Session 2026-11-25

- Q: Is XX-vs-IK actually still open, or settled? → A: Settled by [ADR 0002](../../docs/adr/0002-noise-xx-for-hop-and-end-to-end-identity.md) — XX for every hop and E2E handshake, accepted and not to be reopened without a superseding ADR. Research check: rust-libp2p's own docs note that XX is "currently guaranteed to provide interoperability with other libp2p implementations," while IK and IX are not — which supports XX as the right first-contact pattern, not just a provisional pick. IK remains a possible later optimisation once a responder's static key is already known (session resumption / known-peer dialing), tracked as a future feature, not a pending decision blocking M1/M2.
- Q: What did research turn up for the Noise library choice, with real references? → A: For C#, `Noise.NET` (Metalnem/noise, NuGet 1.0.0) is unmaintained — last published 2018-05-30, implementing spec revision 33, not the current revision 34. Two newer candidates (`Torann`, revision 34; `HeroCrypt`, confirmed .NET 10.0 support) had no confirmed maintenance track record either. **Settled 2026-11-25** ([ADR 0015](../../docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md)): forked Metalnem/noise's own source into `src/dotnet/vendor/Noise/` and retargeted it to `net10.0` — one real fix needed (an `unchecked` cast in a test), and upstream's own cacophony/multipsk/fallback vectors pass unmodified. Consumed as a `ProjectReference`, not a NuGet package. For Node (**superseded** by the 2026-11-26 spike below and ADR 0016), desk research favoured `@chainsafe/libp2p-noise`: the libp2p Noise spec documents its full suite as `Noise_XX_25519_ChaChaPoly_SHA256` — an exact match for ADR 0002 — it is actively versioned (v16/v17 as of this check), and its default crypto backend is `@noble/curves`/`@noble/ciphers` (pure JS, same shared-hosting constraint the original `noise-handshake` pick was chosen for). `noise-handshake`'s own published usage example uses the `IK` pattern, not `XX`, and its last-publish date could not be confirmed — downgraded from primary pick to an alternative to double-check in the spike, not ruled out outright.
- Q: What does research say about CRL/OCSP-unreachable handling? → A: There is no single RFC mandate; browsers split between soft-fail (most, by default) and hard-fail (Firefox's stated goal, RFC 7633 Must-Staple as the hard-fail signalling mechanism). The spec's existing design — WARN for `CA_TRUSTED`, REJECT for `PRIVATE_CA` with a CRL past its next-update — already sits on the hard-fail side for the case the project actually controls (its own private CA), while soft-failing the case it does not control (a third-party public CA's responder being down). This is reinforced by the project's own 7-day certificate lifetime (FR-009-06): Firefox itself skips revocation checking for certificates valid under 10 days, since a short lifetime already bounds the exposure. Kept as designed; not changed by this research pass.

### Session 2026-11-26 — Node Noise library, hands-on spike

Both candidates from the Open question were installed and their actual source inspected (not just documentation), the same rigor as the C# spike (ADR 0015). **Neither is usable as originally framed:**

- `noise-handshake` (v4.2.1): its `HANDSHAKES.XX` pattern is correct (`[E]`, `[E,EE,S,ES]`, `[S,SE]`) and it does use X25519 + ChaChaPoly — but its hash/KDF (`hkdf.js`, `hmac.js`) is **hardcoded to BLAKE2b** (`HASHLEN = 64`), with no SHA256 option anywhere in the module. It cannot produce `Noise_XX_25519_ChaChaPoly_SHA256`'s handshake hash at all, so it cannot interoperate with the C# side under any configuration — a hard disqualifier, not a maintenance concern. (It also pulls in `sodium-universal`, a native-binding-with-fallback module, undercutting the original "pure JS, no native modules" reason it was picked.)
- `@chainsafe/libp2p-noise` (v17.0.0): internally hardcodes exactly `protocolName: 'Noise_XX_25519_ChaChaPoly_SHA256'` (`performHandshake.js`) with SHA256 from `@noble/hashes` or `node:crypto` — a byte-for-byte cipher-suite match. But the raw primitives that would let us embed our own `IdentityPayload` in messages 2/3 and read out the handshake hash (`XXHandshakeState`, `SymmetricState.h`) live in `dist/src/protocol.js`, which is **not listed in the package's `exports` map** (`package.json`: only `"."` and `"./crypto"` are public) — Node's module resolution refuses to import it from application code. The package's only public API is the full libp2p `ConnectionEncrypter` (`secureInbound`/`secureOutbound`), shaped around libp2p's own `PeerId`/`MessageStream`/extension-payload model, not a raw payload-in/hash-out primitive. Using the internal path would mean depending on an unexported, unsupported surface that can break on any patch release.

**Security audit of the vendored C# fork (2026-11-26):** checked against the CVE patterns that have hit other Noise implementations (flynn/noise's CVE-2021-4239 nonce-desync DoS, noise-java's CVE-2020-25021/22/23 bounds-check gaps) — neither is present; see [ADR 0015](../../docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md)'s new Security audit section and `src/dotnet/vendor/Noise.Tests/SecurityHardeningTest.cs`, which proves it empirically rather than by code reading alone.

**Settled (2026-11-26) — [ADR 0016](../../docs/adr/0016-vendor-noise-xx-for-node-over-noble.md):** vendored a small hand-written `XX`-only state machine at `src/node/vendor/noise/` (`@mcpbridge/vendor-noise`) over `@noble/curves`/`@noble/ciphers`/`@noble/hashes` — `node:crypto` was considered too (it has the three primitives, confirmed by running them) but was passed over because X25519 keys there only export through a fixed-offset ASN.1 envelope, not the raw bytes the Noise spec and `@noble/curves` both operate on directly. The primitives come from maintained libraries; only the state machine that orchestrates them per the Noise spec is the project's own. The protocol allows that temporarily (next entry). Validated against the official cacophony vector for this exact suite (byte-exact ciphertext and handshake hash), the same CVE-pattern regression tests ported from the C# fork's `SecurityHardeningTest.cs`, and a round-trip test across payload sizes and a rekey — 16 tests, all passing. Writing the rekey logic against spec also surfaced a real bug in the C# fork's own `Rekey()` (took the AEAD tag instead of the ciphertext bytes); fixed in the same change, see ADR 0015's update.

- Q: May the project use its own handshake code instead of a maintained library? → A: Yes, as a temporary relaxation approved by David on 2026-11-26, until a suitable library arises. Primitives MUST still come from maintained libraries. Each release includes a check for a suitable library; the protocol's Libraries section and [ADR 0016](../../docs/adr/0016-vendor-noise-xx-for-node-over-noble.md) ("When this ends") give the conditions.

### OWASP controls Noise itself delegates to the application layer (2026-11-26)

Noise's spec intentionally leaves three things to the application; checked each against what this feature and its siblings already specify, rather than treating them as new work:

- **A02 (Cryptographic Failures) — rekey before 2^64, strong ephemeral-key entropy.** Already covered: `rekey_after_messages` (1,048,576 / 2^20, `003-transport-framing`'s limits table) forces a rekey or fresh session many orders of magnitude before the nonce space is a concern. Entropy is covered too: the vendored fork's `Curve25519.GenerateKeyPair()` sources key material from `Utilities.GetRandomBytes`, which wraps `System.Security.Cryptography.RandomNumberGenerator.Create()` — the OS CSPRNG, not a weaker source.
- **A04 (Insecure Design) — no state-mutating 0-RTT payload in `IK`/`NK` without anti-replay.** Not applicable by construction: [ADR 0002](../../docs/adr/0002-noise-xx-for-hop-and-end-to-end-identity.md) mandates `XX` for every hop and E2E handshake, never `IK`/`NK`, specifically because first contact doesn't know the responder's static key — so there is no 0-RTT payload carrying a state-mutating request to replay. Where we *do* add a session-shortcut mechanism later (003's session tickets, 005's local-token rotation), both were already specified with exactly this control's shape: one-time/idempotent plus a TTL window, so presenting a captured ticket or token twice is a no-op rather than a replayed accept — the same principle OWASP asks for, applied to our own shortcut rather than to Noise's handshake payload.
- **A07 (Identification and Authentication Failures) — a handshake proves key possession, not identity; pin/allowlist immediately after.** Already the spec's whole point, not a gap: Constitution Principle II requires all three trust factors (certificate under the trust policy, API key proof, IP approval) before a peer is accepted, and `EvaluatePeerHandler` (FR-001-10) runs immediately once the identity payload arrives in messages 2/3 — an unrecognized or untrusted peer is rejected (`PeerRejected`) before any application data flows, never after.

## User stories

### US1 - Node proves identity on a hop (P1)

An LMCPC dials the bridge and both sides exchange identity payloads inside Noise messages 2 and 3, so neither a proxy nor a passive observer sees certificates or key ids.

**Independent test:** Run a C# LMCPC against a C# bridge with fixed test keys and compare the handshake transcript to the vector in `testvectors/noise/`.

**Acceptance scenarios**

1. Given a node with a valid certificate and API key, when it completes Noise XX with the bridge, then the bridge sends `HandshakeResult` with the node's trust level, scopes and the agreed features.
2. Given an identity payload whose certificate signature is over a different handshake hash, when the verifier checks it, then the connection closes with `UNAUTHENTICATED`.
3. Given a signature made with the `mcpbridge/v1/e2e` label on a hop handshake, when it is verified, then it fails (labels are never interchangeable).

### US2 - Operator sees and decides trust warnings (P1)

A certificate from an unknown CA, self-signed, expiring within 14 days or with a weak key is held as WARN until an operator decides.

**Independent test:** Present a self-signed certificate and check that the connection waits in TrustPending, then proceeds after acceptance with a typed fingerprint.

**Acceptance scenarios**

1. Given a self-signed certificate and the production profile, when the operator clicks accept without typing the fingerprint, then the acceptance is refused.
2. Given a WARN certificate, when the operator enters the matching fingerprint, then a pin is stored, a warning-level log entry is written and the handshake continues.
3. Given no decision in 60 s, when the timeout passes, then the connection closes with `TRUST_PENDING` and the pending item stays listed.

### US3 - Admin issues, rotates and revokes API keys (P2)

API keys are Ed25519 key pairs with scopes and validity dates, revocable without touching the certificate.

**Independent test:** Issue a key, connect with it, issue a second key, connect with the second, revoke the first and check the first is refused.

**Acceptance scenarios**

1. Given a newly issued key, when it is returned to the admin, then the private key is shown once and only the public key is stored.
2. Given two valid keys for one node, when either is used, then both are accepted (rotation).
3. Given a revoked key, when a node signs with it, then the handshake fails with `UNAUTHENTICATED`.

## Edge cases

- The certificate pin changes without a signed rotation notice: REJECT with `CERT_INVALID`.
- Deployment id in the certificate SAN differs from the verifier's deployment: REJECT.
- Revocation endpoint (CRL/OCSP) unreachable: [ASSUMPTION] treat as WARN for CA_TRUSTED, REJECT for PRIVATE_CA with a stale CRL older than its next-update.
- Key below policy (RSA < 3072): WARN.
- Clock skew makes a 7-day certificate look not-yet-valid: allow 5 minutes skew. [ASSUMPTION]
- A peer sends an X25519 public key of low order, so the shared secret would be all zeros: the handshake fails with an error (FR-001-13). [ASSUMPTION]

## Functional requirements

| Id | Requirement |
|---|---|
| FR-001-01 | Every hop and every bridged session MUST start with `Noise_XX_25519_ChaChaPoly_SHA256` (Noise rev 34). Its primitives MUST come from maintained libraries. Its state machine MUST come from a suitable maintained library, except that the project's own MAY be used only while none exists for that stack, and MUST be replaced once one does (protocol, Libraries; ADR 0016). |
| FR-001-02 | Noise messages 2 and 3 MUST carry an encrypted `IdentityPayload` with the certificate chain, API key id, and two signatures over the handshake hash, each prefixed with the label `mcpbridge/v1/hop` or `mcpbridge/v1/e2e`. |
| FR-001-03 | The verifier MUST rate each peer certificate as PINNED, CA_TRUSTED, PRIVATE_CA, WARN or REJECT using the table in the protocol. |
| FR-001-04 | The certificate MUST bind the node id in a SAN URI, and the deployment id MUST match the verifier's deployment. |
| FR-001-05 | Minimum key policy MUST be Ed25519, ECDSA P-256 or RSA 3072; weaker keys rate WARN. |
| FR-001-06 | A WARN certificate MUST hold the connection for an operator decision for at most 60 s; under the production profile acceptance MUST require a typed or scanned fingerprint. |
| FR-001-07 | Every acceptance MUST store a pin and log at warning level. |
| FR-001-08 | Revocation MUST be checked by the verifying node itself (CRL or OCSP), never delegated to the bridge. |
| FR-001-09 | API keys MUST be Ed25519 key pairs with key id, scopes (connect, publish, subscribe, admin) and validity dates; verifiers MUST store only the public key. |
| FR-001-10 | Up to two API keys MAY be valid for one node at once. |
| FR-001-11 | Bearer and shared-secret API keys MUST NOT be implemented. |
| FR-001-12 | Certificates of 7 days or less SHOULD be used, and MUST be used for nodes on shared hosts. |
| FR-001-13 | A failed native cryptographic call MUST raise an error and MUST NOT be ignored. A handshake MUST fail with an error when an X25519 operation would give an all-zero shared secret, for example for a low-order peer key. [ASSUMPTION] |
| FR-001-14 | In the current version, the operation that sets a transport nonce counter directly is outdated and MUST NOT be used. It is kept in the copied library, and a build that calls it MUST fail. It MAY be used again only after a spec for session resume requires it. |

## Key entities

- **PeerNode:** a known node (node id, deployment id, role, current pin, next pin, trust level).
- **CertificatePin:** SPKI fingerprint of a peer's certificate key, with when and by whom it was accepted.
- **TrustDecision:** the result of rating a certificate: level plus reasons.
- **ApiKey:** key id, owner node, public key, scopes, valid from/until, revoked at.
- **IdentityPayload:** what a peer presents inside the handshake (wire type).

## Success criteria

| Id | Measure |
|---|---|
| SC-001-01 | A C# and a Node node complete a hop handshake against the shared vectors byte for byte (M2). |
| SC-001-02 | Handshake plus identity checks finish in under 20 ms on a LAN for Ed25519 certificates. [ASSUMPTION] |
| SC-001-03 | 100% of WARN acceptances in the production profile carry a typed fingerprint in the audit log. |

## Open questions

- [ASSUMPTION] Revocation source unreachable: WARN for CA_TRUSTED, REJECT for PRIVATE_CA with a CRL past its next-update. Research (Clarifications, 2026-11-26) supports this design, but it has not been confirmed by David.
- [ASSUMPTION] Node ids come from a certificate SAN URI of the form `mcpbridge://<deployment>/<node>` (`data-model.md`).
- [ASSUMPTION] Each side signs the Noise `h` value current when it writes its payload, so the signatures in messages 2 and 3 differ (`contracts/identity-payload.md`).
- [ASSUMPTION] Clock skew tolerance of 5 minutes for certificate validity.
- [ASSUMPTION] FR-001-13 rejects a low-order peer key. Noise rev 34 section 4.1 allows either an error or an output that does not depend on the private key; section 12.1 (25519) allows the error but discourages it. This chooses the error, which the Node stack's `@noble/curves` already raises. David to confirm.
- [ASSUMPTION] SC-001-02's 20 ms LAN budget for handshake plus identity checks; to measure at the M1 gate.

## Normative source (protocol v0.3, verbatim)

> Copied from `docs/protocol/mcpbridge-protocol-v0.3.md`. If they differ, the protocol doc wins and this copy must be refreshed.

#### Handshake: Noise XX with identity payloads

Every hop (node ↔ bridge) and every bridged session (EMCPC ↔ LMCPC) MUST start with `Noise_XX_25519_ChaChaPoly_SHA256`, exactly as defined in the Noise Protocol Framework, revision 34. XX is used rather than IK, because a first contact does not know the responder's static key; IK can be added later as a feature.

- Each node has a long-term X25519 Noise static key.
- Noise messages 2 (responder) and 3 (initiator) carry an encrypted `IdentityPayload`: the certificate chain, the API key id, and two Ed25519 or ECDSA signatures over the Noise handshake hash, one by the certificate key and one by the API key. Each signature is prefixed with a context label (`mcpbridge/v1/hop` or `mcpbridge/v1/e2e`) so keys are never reused across purposes.
- Because identity travels inside messages 2 and 3, a proxy or passive observer never sees certificates or key ids, and the bridge never sees the end-to-end identities.
- After the handshake, every frame body on that stream is encrypted with the Noise transport keys. TLS underneath can be terminated by anything without exposing or altering frames.
- The Noise handshake hash is the channel binding: proofs are tied to this exact handshake, so they cannot be replayed or spliced onto another connection. No TLS exporter is needed.


#### Factor 1: certificates, CA-agnostic, with trust warnings

Any certificate source is allowed: a private CA, an open-source or ACME CA, or a commercial CA. The certificate binds the node id (SAN URI `mcpbridge://<deployment_id>/node/<node_id>`) to the signing key; the signature over the handshake hash proves possession.

| Trust level | When | Result |
|---|---|---|
| PINNED | Certificate key fingerprint matches a stored pin | Accept |
| CA_TRUSTED | Chain ends at a root in the OS or configured store, name matches | Accept, then pin |
| PRIVATE_CA | Chain ends at a configured deployment CA | Accept, then pin |
| WARN | Self-signed, unknown CA, expires within 14 days, or key below policy | Hold; operator decides (see Operator plane) |
| REJECT | Expired, revoked, deployment or node id mismatch, or pin changed without a signed rotation notice | Close with `CERT_INVALID` |

- Minimum key policy: Ed25519, ECDSA P-256, or RSA 3072.
- Short-lived certificates (7 days or less, via ACME or step-ca) are RECOMMENDED, and REQUIRED for nodes on shared hosts.
- Revocation is checked by the verifying node itself (CRL or OCSP), not delegated to the bridge.


#### Factor 2: API keys, asymmetric

- An API key is a separately issued Ed25519 key pair with a key id, scopes (connect, publish, subscribe, admin) and validity dates. It can be revoked without reissuing the certificate.
- The node proves it by signing the handshake hash (above). Verifiers store only the public key, so a stolen database leaks no usable secret.
- Bearer keys and shared-secret keys MUST NOT be implemented; the signature proof covers every case.
- Two API keys MAY be valid for a node at once, for rotation.

