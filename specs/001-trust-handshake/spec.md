# Feature spec: Trust handshake: Noise XX, certificates and API keys

Feature: `001-trust-handshake` · Status: Draft · Milestone: M1 (C#), M2 (Node) · Owner: David · Created: 2026-11-25
Bounded contexts: Trust, Channel · Protocol: [mcpbridge-protocol-v0.3](../../docs/protocol/mcpbridge-protocol-v0.3.md)

## Summary

Every hop (node to bridge) and every bridged session (EMCPC to LMCPC) starts with a Noise XX handshake, after which each side proves its identity in an encrypted message ([ADR 0030](../../docs/adr/0030-node-identity-after-the-noise-handshake.md)). The peer is accepted only if its certificate passes the trust policy and it proves its asymmetric API key over the final handshake hash. No user takes part in this. This feature covers factors 1 and 2; factor 3 (IP approval) is feature 002.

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

### Session 2026-11-30

- Q: Keep rejecting low-order X25519 keys, which Noise rev 34 section 12.1 allows but discourages? (change guide D-1) → A: Yes. FR-001-13 is confirmed.
- Q: Should a trusted certificate be held because it is nearing expiry? (D-6) → A: No. A certificate that matches a stored key is trusted, and expiry warnings are based on the certificate's lifetime. A pin match does not change any REJECT rule, and the answer did not cover weak keys. **Not yet in the requirements:** the protocol's trust table says "expires within 14 days", so the protocol, an ADR and this spec change together once the lifetime threshold is chosen.
- Q: Replace the hand-written HKDF in the copied library with the .NET one? (D-7) → A: Yes, and keep BLAKE2 for compliance. `System.Security.Cryptography` has no BLAKE2, so the replacement covers the SHA-2 suites only (see Open questions).
- Q: From what point should an expiry warning start? → A: Sooner; try 3 or 7 days, because exposure must be reduced. **Tried, not yet settled.** A fixed 7 days would warn on every certificate of 7 days or less from the moment it is issued, and a fixed 3 days on every one of 3 days or less. With "at most half of the lifetime" added, neither warns at issue: 7 days then starts at 3.5 days left on a 7-day certificate and at 7 days left on a 90-day one. A warning does not limit how long a stolen key works; the certificate's lifetime and revocation do.
- Q: Is a fixed warning period acceptable, given that 7 fixed days would warn on every certificate of 7 days or less as soon as it is issued? → A: That concern is right. A fixed length applies only if the user decides it, and it is not recommended. **Settled:** the default follows the certificate's lifetime (FR-001-15); a fixed period is an operator's choice (FR-001-16). "Fixed length" is read as a fixed warning period; no limit on certificate lifetime was added. [ADR 0022](../../docs/adr/0022-expiry-warnings-follow-certificate-lifetime.md).
- Q: Should a saved certificate with a weak key be held? → A: Yes, hold it. The weak certificate must be warned as an obvious risk, and the user must not be encouraged into bad practice. (This replaces a first reply of "no" that the owner interrupted and rewrote.) **Settled:** FR-001-17, FR-001-18 and [ADR 0023](../../docs/adr/0023-weak-keys-are-held-and-shown-as-a-risk.md).
- Q: How long should accepting a weak key warning last? → A: Option A, only for the connection being held; hold it again at the next new check. Also: write the alert clearly and precisely, and indicate the main reason, the type of weakness. **Settled:** FR-001-19 and [the warning contract](contracts/weak-key-warning.md).
- Q: Do app sessions need separate approval, even while the approved node connection stays open? → A: Yes, session control is needed. **Settled:** every held check is approved on its own (FR-001-20). The recommended alternative, one approval covering the sessions of an open connection, was not chosen.
- Q: A node with a weak key can raise a held check for every session. Should held certificate checks be limited? → A: Option B, separate configurable limits for certificate checks. **Settled:** FR-001-21 and FR-001-22 ([ADR 0024](../../docs/adr/0024-held-certificate-checks-have-their-own-limits.md)). Reusing the limits on connections waiting for approval was recommended and not chosen.
- Q: Should the Development profile allow one-click acceptance of a weak key? → A: Option A. A weak key always requires the fingerprint, including in Development (FR-001-06). Other warnings keep the Development behaviour.
- Q: Should stronger elliptic-curve keys be accepted? → A: Option A. P-384 and P-521 meet the minimum (FR-001-05, [ADR 0025](../../docs/adr/0025-p384-and-p521-meet-the-minimum-key-policy.md)). All other certificate checks still apply.
- Correction to the A02 answer of 2026-11-26: rekeying does not reset the nonce counter, so `rekey_after_messages` does not keep it away from its limit. The limit is out of reach in practice, and the library stops at it ([ADR 0021](../../docs/adr/0021-rekey-with-noise-rekey.md)).

### Session 2026-12-01

- Q: Which identity signature design: sign in the middle of the handshake (A), send identity after it (B), or sign the Noise static key (C)? → A: "B, don't mix user Id verification with traffic authentication". **Settled:** FR-001-02, FR-001-28.
- Q: How far does keeping users apart go: the new node design only, local clients too, or the MCP side too? → A: The node design only. ADR 0027 and ADR 0028 stay as accepted. **Settled:** FR-001-27.
- Q: Should each signature name the signer's role and the factor, and must the certificate key and API key differ? → A: Yes. **Settled:** FR-001-23. The order of checks (FR-001-24) is a correction from the protocol's own rule on held checks.
- Q: Fix one signature scheme for each key type, verify Ed25519 strictly and refuse low-order keys at enrolment? → A: Yes. **Settled:** FR-001-25.
- Q: How should weak keys be handled? → A: Hold them where proof of possession is defined, and reject any key without one. **Settled:** FR-001-26, [ADR 0031](../../docs/adr/0031-a-weak-key-is-held-only-if-its-proof-is-defined.md). This narrows FR-001-05, FR-001-17 and FR-001-18.
- Q: What is the largest RSA key? (Measured first: [ADR 0032](../../docs/adr/0032-rsa-keys-have-size-and-exponent-limits.md), Evidence.) → A: 8192 bits.
- Q: Accept an exponent rule (odd, at least 65537, at most 64 bits), and apply both limits to the whole chain? → A: Yes. A library accepted a signature made without a private key under exponent 1.
- Q: Reject RSA keys below 2048 bits? → A: Yes. **Settled:** FR-001-29; FR-001-05 and FR-001-26 change with it.
- Q: Accept ADR 0032? → A: Accepted, with the smallest size applying to every certificate in the chain, and certificates added by the platform checked once the chain is built.
- Q: Which Ed25519 verification equation, found open while writing the vectors? → A: "cofactorless": without the cofactor. A rule for a low-order `R` was needed too and was not part of the answer ([ADR 0033](../../docs/adr/0033-ed25519-verification-without-the-cofactor.md)).
- Q: Accept ADR 0033? → A: Accepted, the rule on a low-order `R` included. The owner also asked to resolve the cofactor in the next round.
- Q: What are the minimum and maximum recommended cofactor values, or keep it at 0? → A: "keep 0". Both RFC 8032 and FIPS 186-5 allow the check without the cofactor and recommend neither form; the values defined are 0 and 3. Nothing changes ([ADR 0033](../../docs/adr/0033-ed25519-verification-without-the-cofactor.md), Follow-up).
- Q: Accept ADR 0030 and ADR 0031? → A: Both accepted. This also settles the empty handshake payloads, the exact label strings, what a rejection logs, and the 10 s and 70 s waits (FR-001-02, FR-001-23, FR-001-26, FR-001-28).

## User stories

### US1 - Node proves identity on a hop (P1)

An LMCPC dials the bridge, they complete Noise XX, and then both send their identity payloads encrypted, the responder first, so neither a proxy nor a passive observer sees certificates or key ids.

**Independent test:** Run a C# LMCPC against a C# bridge with fixed test keys and compare the handshake transcript to the vector in `testvectors/noise/`.

**Acceptance scenarios**

1. Given a node with a valid certificate and API key, when it completes Noise XX and sends a valid identity message after the bridge's, then the bridge sends `HandshakeResult` with the node's trust level, scopes and the agreed features.
2. Given an identity payload whose certificate signature is over another handshake's final hash, when the verifier checks it, then the connection closes with `UNAUTHENTICATED`.
3. Given a signature made with the label of the other leg, the other role or the other factor, when it is verified, then it fails; the one made with the expected label passes.
4. Given an initiator that returns the responder's own certificate and signatures as its identity, when the responder verifies them, then they fail.
5. Given a stream where both identities have not passed, when anything but the next expected message arrives, then the stream closes and no application data has been sent.

### US2 - Operator sees and decides trust warnings (P1)

A certificate from an unknown CA, self-signed, nearing expiry (FR-001-15) or with a weak key is held as WARN until an operator decides. A certificate that matches a stored pin is not held for nearing expiry, but is still held for a weak key (FR-001-17).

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
- Key below policy that can prove possession (RSA 2048 to 3071 bits): WARN. A key with no signature scheme: REJECT (FR-001-26).
- Clock skew makes a 7-day certificate look not-yet-valid: allow 5 minutes skew. [ASSUMPTION]
- A 7-day certificate with exactly 3.5 days left is not yet nearing expiry; with less, it is. A 90-day certificate starts when less than 7 days remain (FR-001-15).
- An RSA 3072 certificate that matches a stored pin is accepted. A pinned RSA certificate of 2048 bits, and one that matches the announced next pin, is held as WARN (FR-001-17).
- Two sessions are opened over an accepted connection of a node with a weak key: each session's checks are held, and accepting one leaves the other held (FR-001-20). In one session, the bridge and the other endpoint each check the node and each decides for itself.
- With the default limits, a fourth held check for one certificate key is held and a fifth is closed. A thirty-second held check in total is held and a thirty-third is closed. When one is decided or ends, the next is held (FR-001-21, FR-001-22).
- A peer advertises low limits in `Hello`: the verifier's hold limits do not change (FR-001-21).
- Development profile: a self-signed RSA 3072 certificate can be accepted with a click. A self-signed RSA certificate of 2048 bits cannot: a click or a wrong fingerprint is refused, and the correct fingerprint is accepted (FR-001-06).
- Certificates with ECDSA P-256, P-384 and P-521 keys do not rate WARN for their key. A P-224 certificate is rejected while no curve below P-256 is listed. A certificate on another curve, such as secp256k1, is rejected, and the log does not call its key weak (FR-001-05, FR-001-26).
- A newly issued certificate of any lifetime is not nearing expiry under the default. Under a fixed period as long as its lifetime or longer, it is (FR-001-16).
- A peer sends an X25519 public key of low order, so the shared secret would be all zeros: the handshake fails with an error (FR-001-13).
- A peer holds a copy of another node's certificate but not its key: the certificate signature fails, and nothing is held, counted, alerted, accepted or pinned (FR-001-24).
- An API public key equal to the certificate's public key is refused at enrolment and at verification; another Ed25519 key passes (FR-001-23).
- A low-order Ed25519 key is refused at enrolment and at verification; an ordinary key passes (FR-001-25).
- An ECDSA signature passes in IEEE P1363 form with a high or a low S, and fails in DER form. An RSA-PSS signature with a 32-byte salt passes; a PKCS#1 v1.5 signature fails (FR-001-25).
- The initiator holds the responder's check for almost 60 s: the responder is still waiting. An initiator that receives `HandshakeResult` before the responder's identity closes the stream (FR-001-28).
- A user is allowed for an endpoint and the node fails one factor: the node is refused (FR-001-27).
- RSA sizes: 2047 bits is rejected and 2048 is held as weak; 3071 is held and 3072 meets the policy; 8192 meets it and 8193 is rejected (FR-001-29).
- RSA exponents: 65537 and 2^64 − 1 are within the limits; 1, 3, 65535, 65536 and 2^64 + 1 are not. A signature that exponent 1 would accept is never verified (FR-001-29).
- A leaf within the limits whose chain includes an 8193-bit key is rejected before any signature is verified with a key of the certificates sent (FR-001-29).

## Functional requirements

| Id | Requirement |
|---|---|
| FR-001-01 | Every hop and every bridged session MUST start with `Noise_XX_25519_ChaChaPoly_SHA256` (Noise rev 34). Its primitives MUST come from maintained libraries. Its state machine MUST come from a suitable maintained library, except that the project's own MAY be used only while none exists for that stack, and MUST be replaced once one does (protocol, Libraries; ADR 0016). |
| FR-001-02 | After the Noise handshake has ended, each side MUST send its `IdentityPayload` (certificate chain, API key id, two signatures over the final handshake hash, features and limits) as an encrypted transport message, the responder first. The initiator MUST send its own only after the responder's identity has passed. The three handshake payloads MUST be empty. |
| FR-001-03 | The verifier MUST rate each peer certificate as PINNED, CA_TRUSTED, PRIVATE_CA, WARN or REJECT using the table in the protocol. |
| FR-001-04 | The certificate MUST bind the node id in a SAN URI, and the deployment id MUST match the verifier's deployment. |
| FR-001-05 | Minimum key policy MUST be Ed25519, ECDSA on P-256, P-384 or P-521, or RSA 3072 to 8192 (FR-001-29). A weaker key rates WARN only if its proof of possession is defined; every other key outside the policy rates REJECT (FR-001-26). |
| FR-001-06 | A WARN certificate MUST hold the connection for an operator decision for at most 60 s; under the production profile acceptance MUST require a typed or scanned fingerprint. For a key below the minimum policy, every profile MUST require it. |
| FR-001-07 | Every acceptance MUST store a pin and log at warning level. |
| FR-001-08 | Revocation MUST be checked by the verifying node itself (CRL or OCSP), never delegated to the bridge. |
| FR-001-09 | API keys MUST be Ed25519 key pairs with key id, scopes (connect, publish, subscribe, admin) and validity dates; verifiers MUST store only the public key. |
| FR-001-10 | Up to two API keys MAY be valid for one node at once. |
| FR-001-11 | Bearer and shared-secret API keys MUST NOT be implemented. |
| FR-001-12 | Certificates of 7 days or less SHOULD be used, and MUST be used for nodes on shared hosts. |
| FR-001-13 | A failed native cryptographic call MUST raise an error and MUST NOT be ignored. A handshake MUST fail with an error when an X25519 operation would give an all-zero shared secret, for example for a low-order peer key. |
| FR-001-14 | In the current version, the operation that sets a transport nonce counter directly is outdated and MUST NOT be used. It is kept in the copied library, and a build that calls it MUST fail. It MAY be used again only after a spec for session resume requires it. |
| FR-001-15 | By default, a certificate MUST count as nearing expiry only when the time left until it expires is less than the smaller of 7 days and half of its lifetime. A certificate that matches a stored pin MUST NOT be held for it. The REJECT conditions still apply. |
| FR-001-16 | An operator MAY replace the default with a fixed warning period. It is NOT RECOMMENDED. It MUST apply only when the operator sets it. |
| FR-001-17 | A certificate with a key below the minimum policy MUST NOT be accepted because it matches a stored pin or the announced next pin: it rates WARN, or REJECT under FR-001-26. |
| FR-001-18 | Every surface that shows a weak key warning MUST lead with the main reason, naming the type of weakness, in the wording of [the warning contract](contracts/weak-key-warning.md). It MUST say plainly that this is a security risk, show the key's algorithm, size or curve and the minimum policy, and recommend replacing the certificate. It MUST NOT make acceptance the default, preselected or recommended choice. No setting MUST be able to hide or turn off the warning, and the log and audit entry of an acceptance MUST say that a weak key was accepted and which type. The profile rule of FR-001-06 still applies. [ASSUMPTION] |
| FR-001-19 | Accepting a weak key warning MUST cover only the connection that is on hold. A decision given after that connection has closed MUST accept nothing. Every later trust check MUST hold the certificate again, also after the acceptance has stored a pin. |
| FR-001-20 | Each held trust check MUST be decided on its own: an accepted node connection MUST NOT cover its sessions, and one acceptance MUST NOT cover another check. Each pending item MUST say what it applies to: the node connection, or a session by its alias and endpoint, and whether the check is the hop or the end-to-end one. No action MUST accept several held weak key checks at once. [ASSUMPTION] on the last sentence. |
| FR-001-21 | A verifier MUST limit held certificate checks with two settings of its own: for each peer certificate key (default 4) and in total (default 32), each from 1 to 1 024. They MUST NOT be advertised, negotiated or changed by a peer. A check MUST be held and counted only after the peer has proven it holds the certificate key. [ASSUMPTION] on the defaults and ranges. |
| FR-001-22 | A check over either limit MUST be closed without being accepted, as pending trust, and MUST be logged. It MUST NOT raise an alert of its own. The operator SHOULD be shown how many checks were refused for the limits. [ASSUMPTION] on the last sentence. |
| FR-001-23 | Each identity signature MUST be over an ASCII label followed by the 32-byte final handshake hash. The label MUST name the leg, the signer's role and the factor: `mcpbridge/v1/<hop\|e2e>/<initiator\|responder>/<cert\|apikey>`. The verifier MUST build it from what it expects. An API public key equal to the certificate's public key MUST be refused at enrolment and at verification. |
| FR-001-24 | A verifier MUST check in this order: size, decoding and version; that the RSA keys sent are within FR-001-29 and the leaf key has a signature scheme; the certificate signature; the certificate rating with revocation; then the API key and its signature, validity and scope. Before the certificate signature verifies, nothing MUST be held, counted, alerted, accepted or pinned for that certificate. |
| FR-001-25 | The verifier MUST take the signature scheme from the public key it parsed. Ed25519 MUST be verified without the cofactor, with `S` below the group order; a low-order public key, in any encoding, MUST be refused at enrolment and at verification, and a signature with a low-order `R` MUST be refused. The low-order checks MUST NOT rest on a library unless the shared vectors show that it refuses those cases. ECDSA MUST use SHA-256, SHA-384 or SHA-512 for P-256, P-384 or P-521, in IEEE P1363 form, accepting high and low S. RSA MUST use PSS with SHA-256, MGF1 with SHA-256 and a 32-byte salt; PKCS#1 v1.5 MUST be refused. Signature bytes MUST NOT serve as an identifier or detect replays. |
| FR-001-26 | A key with no defined signature scheme MUST rate REJECT and MUST NOT be held. The only weak keys with a scheme are RSA from 2048 to 3071 bits, with the RSA scheme of FR-001-25; no elliptic curve below P-256 is listed. The rejection MUST be logged with the key's algorithm and size or curve, and MUST NOT call an unlisted key type weak. |
| FR-001-27 | Node authentication MUST NOT involve user validation. An identity message MUST NOT carry a user token or claim. A user token MUST NOT count as a factor or replace, complete or rescue a node check. A node's rating and acceptance MUST NOT depend on a user. |
| FR-001-28 | Until both identities have passed, each side MUST accept only the next expected message, MUST close the stream on anything else, and MUST NOT send application data. `HandshakeResult` or `SessionAccepted` MUST be sent only after the initiator's identity has passed. An identity message MUST fit one Noise message, checked before parsing. The initiator MUST wait at most 10 s for the responder's identity, counted from sending message 3; the limit of each of the other two waits MUST be 70 s, counted from sending its own identity. |
| FR-001-29 | An RSA certificate key MUST have a modulus of 2048 to 8192 bits and an odd public exponent from 65537 up to 2^64 − 1. A certificate whose leaf or chain has a key outside this MUST rate REJECT and MUST NOT be held. Each stack MUST check this in its own code: for the certificates sent, before any signature is verified with their keys; for certificates the platform adds while building the chain, before the result is used. |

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
- [NEEDS CLARIFICATION] Which elliptic curves below P-256, if any, may be held, and with which scheme? Until a list exists, each is rejected (FR-001-26, ADR 0031).
- [NEEDS CLARIFICATION] Should a verifier also refuse a peer that presents the verifier's own certificate or API key? The role label already stops a reflected signature, and roles that share a node (modes B and C) might share a credential (ADR 0030).
- [NEEDS CLARIFICATION] How many streams that have not yet passed both identities may a listener hold, for each source and in total? A wait of up to 70 s has no count limit yet.
- [NEEDS CLARIFICATION] Should the limits of FR-001-29 also cover revocation list and OCSP signing keys that are not in the chain, and identity provider keys for user tokens (ADR 0032)?
- [ASSUMPTION] FR-001-29: from memory, some older public root certificates use exponent 3, so a chain that ends at one would be rejected. Not checked.
- [ASSUMPTION] Clock skew tolerance of 5 minutes for certificate validity.
- [ASSUMPTION] D-6: the default's two numbers, 7 days and half of the lifetime, come from the recommendation made while trying the owner's "3 or 7 days". The owner settled that a fixed period is only an operator's choice, but did not restate the numbers.
- [ASSUMPTION] D-6: a fixed period is a positive length of time. No upper limit or setting name is set yet (plan).
- [NEEDS CLARIFICATION] D-6: should the operator still be told when a pinned certificate is nearing expiry, so that a renewal is not missed before it is rejected as expired?
- [ASSUMPTION] FR-001-18: that no setting can hide the warning, and that the log and audit entry name the weak key, is how "warned as an obvious risk" and "not encouraged into bad practice" are read here.
- [ASSUMPTION] FR-001-20: that no single action may accept several held weak key checks follows from "separate approval"; the owner did not say it in those words.
- [ASSUMPTION] FR-001-21: the owner chose separate limits without numbers. The defaults (4 for each key, 32 in total) and the range (1 to 1 024) are proposed. The total is far below the 256 for connections waiting for approval because each held check needs a person within 60 s.
- [ASSUMPTION] FR-001-21: the first limit counts by certificate key, not address prefix, because the end-to-end verifier does not see the peer's address. Someone with many keys can still fill the total and keep other checks out for up to 60 s at a time.
- [ASSUMPTION] FR-001-22: a refused check closes as pending trust, so the peer retries later, and the operator sees a count of refusals.
- [ASSUMPTION] D-7: the protocol's rule that HKDF comes from a maintained library is met by using the .NET HKDF for the project's suite. The hand-written code remains only for BLAKE2 suites, which the handshake wrapper never selects (change guide SEC-06).
- [ASSUMPTION] SC-001-02's 20 ms LAN budget for handshake plus identity checks; to measure at the M1 gate. ADR 0030 adds one round trip, which uses part of it.

## Normative source (protocol v0.3, verbatim)

> Copied from `docs/protocol/mcpbridge-protocol-v0.3.md`. If they differ, the protocol doc wins and this copy must be refreshed.

#### Handshake: Noise XX, then identity messages

Every hop (node ↔ bridge) and every bridged session (EMCPC ↔ LMCPC) MUST start with `Noise_XX_25519_ChaChaPoly_SHA256`, exactly as defined in the Noise Protocol Framework, revision 34. XX is used rather than IK, because a first contact does not know the responder's static key; IK can be added later as a feature.

- Each node has a long-term X25519 Noise static key.
- The payloads of Noise messages 1, 2 and 3 MUST be empty.
- When the handshake has ended, each side sends an `IdentityPayload` as an encrypted Noise transport message: the certificate chain, the API key id, two signatures (one by the certificate key, one by the API key), and its features and limits ([ADR 0030](../../docs/adr/0030-node-identity-after-the-noise-handshake.md)).
- Because identity travels encrypted, a proxy or passive observer never sees certificates or key ids, and the bridge never sees the end-to-end identities.
- After the handshake, every frame body on that stream is encrypted with the Noise transport keys. TLS underneath can be terminated by anything without exposing or altering frames.
- The final handshake hash is the channel binding: each identity signature is made over it, so a proof fits one handshake only and cannot be replayed or spliced onto another connection. The hash is not a secret, and knowing it proves nothing. No TLS exporter is needed.

##### Identity messages

| Step | From | Noise transport message |
|---|---|---|
| 1 | Responder | `IdentityPayload` |
| 2 | Initiator | `IdentityPayload`. It MUST NOT be sent before step 1 has passed every check |
| 3 | Responder | `HandshakeResult` on a hop, `SessionAccepted` end to end. It MUST NOT be sent before step 2 has passed every check |

- On a hop the identity is `HopMessage.identity`; end to end it is `E2eMessage.identity`.
- Until both identities have passed, the stream is encrypted but not authenticated. Each side MUST accept only the message that comes next, and MUST close the stream on anything else. A side MUST NOT send application data.
- An identity message MUST fit in one Noise transport message (at most 65 535 bytes), and its size MUST be checked before it is parsed.
- Each wait MUST be limited. The initiator waits at most 10 s for the responder's identity, counted from sending message 3. The limit on the responder's wait for the initiator's identity, and on the initiator's wait for step 3, is 70 s, each counted from sending its own identity, so that the other side can hold a check for 60 s.

##### Signed input and checks

- Each signature MUST be over an ASCII label, with no terminator, followed by the 32 bytes of the final handshake hash. The label is `mcpbridge/v1/<hop|e2e>/<initiator|responder>/<cert|apikey>`: the leg, the signer's role and the factor.
- The verifier MUST build the label from what it expects, never from anything the peer sends.
- The API key and the certificate key MUST be different keys. An API public key equal to the certificate's public key MUST be refused, at enrolment and at verification.

A verifier MUST check an identity in this order:

1. Message size, decoding and protocol version.
2. Every RSA key in the certificates that the peer sent is within the limits (RSA key limits), and the leaf certificate's key has a signature scheme. If not, the certificate is rejected.
3. The certificate signature verifies. Until it does, the verifier MUST NOT hold, count, alert on, accept or pin anything for that certificate.
4. The certificate is rated, revocation included.
5. The API key is found, differs from the certificate key, its signature verifies, and it is valid and has the scope.

##### Signature schemes

The verifier MUST take the scheme from the public key that it has parsed. No field names an algorithm.

| Key | Signature |
|---|---|
| Ed25519 | MUST be verified with the equation without the cofactor, `[S]B = R + [k]A`, with `S` below the group order. A low-order public key MUST be refused in any encoding, at enrolment and at verification. A signature whose `R` is of low order MUST be refused. A verifier MUST NOT rely on a library for the two low-order rules unless the shared vectors show that it refuses those cases ([ADR 0033](../../docs/adr/0033-ed25519-verification-without-the-cofactor.md)) |
| ECDSA P-256, P-384, P-521 | With SHA-256, SHA-384 and SHA-512. IEEE P1363 encoding, exactly 64, 96 or 132 bytes. Both high and low S MUST be accepted |
| RSA 3072 to 8192 bits | RSASSA-PSS with SHA-256, MGF1 with SHA-256 and a 32-byte salt, set when signing and when verifying. PKCS#1 v1.5 MUST NOT be accepted |
| RSA 2048 to 3071 bits | The same RSA scheme, only so that a weak key can be held ([ADR 0031](../../docs/adr/0031-a-weak-key-is-held-only-if-its-proof-is-defined.md)) |

No other key has a scheme. No elliptic curve below P-256 is listed yet. Signature bytes MUST NOT be used as an identifier or to detect a replay.

##### RSA key limits

An RSA certificate key is within the limits only if its modulus is 2048 to 8192 bits long and its public exponent is odd, from 65537 up to 2^64 − 1 ([ADR 0032](../../docs/adr/0032-rsa-keys-have-size-and-exponent-limits.md)).

- A certificate with a key outside the limits MUST be rejected with `CERT_INVALID` and MUST NOT be held.
- The limits, the smallest size included, apply to the leaf key and to the key of every other certificate in its chain.
- A verifier MUST check them in its own code and MUST NOT rely on a library's limits.
- For the certificates that the peer sent, the check MUST come before any signature is verified with any of their keys. A certificate that the platform adds while building the chain MUST be checked once the chain is built and before the result is used.
- The limits are on keys. They do not change how a certificate authority signs a certificate.

##### Users are not part of node authentication

An identity message MUST NOT carry a user token or a user claim. A user token is none of the three factors: it MUST NOT replace, complete or rescue a node check. A node's rating and acceptance MUST NOT depend on a user. User validation belongs to the two edges described under Local client authentication and External side.


#### Factor 1: certificates, CA-agnostic, with trust warnings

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


#### Factor 2: API keys, asymmetric

- An API key is a separately issued Ed25519 key pair with a key id, scopes (connect, publish, subscribe, admin) and validity dates. It can be revoked without reissuing the certificate.
- The node proves it by signing the final handshake hash (Signed input and checks). An API public key of low order MUST be refused at enrolment. Verifiers store only the public key, so a stolen database leaks no usable secret.
- Bearer and shared-secret API keys MUST NOT be implemented; the signature proof covers every case. No bearer or shared-secret credential authenticates a node, a local client or a connector channel. When a bearer token may identify a user is said under Local client authentication and External side.
- Two API keys MAY be valid for a node at once, for rotation.

