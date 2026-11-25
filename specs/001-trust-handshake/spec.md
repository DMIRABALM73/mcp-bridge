# Feature spec: Trust handshake: Noise XX, certificates and API keys

Feature: `001-trust-handshake` · Status: Draft · Milestone: M1 (C#), M2 (Node) · Owner: David · Created: 2026-11-25
Bounded contexts: Trust, Channel · Protocol: [mcpbridge-protocol-v0.3](../../docs/protocol/mcpbridge-protocol-v0.3.md)

## Summary

Every hop (node to bridge) and every bridged session (EMCPC to LMCPC) proves identity inside one Noise XX handshake. The peer is accepted only if its certificate passes the trust policy and it proves its asymmetric API key over the handshake hash. This feature covers factors 1 and 2; factor 3 (IP approval) is feature 002.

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

## Functional requirements

| Id | Requirement |
|---|---|
| FR-001-01 | Every hop and every bridged session MUST start with `Noise_XX_25519_ChaChaPoly_SHA256` (Noise rev 34) from a maintained library. |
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

- [ASSUMPTION] Package choice for Noise (`Noise.NET` vs other) and Node (`noise-handshake` vs libp2p primitives), to confirm in the spike week.
- [ASSUMPTION] XX now, IK as a later optimisation when the responder key is known.
- [ASSUMPTION] Revocation behaviour when the CRL/OCSP source is unreachable.

## Normative source (protocol v0.3, verbatim)

> Copied from `docs/protocol/mcpbridge-protocol-v0.3.md`. If they differ, the protocol doc wins and this copy must be refreshed.

#### Handshake: Noise XX with identity payloads

Every hop (node ↔ bridge) and every bridged session (EMCPC ↔ LMCPC) MUST start with `Noise_XX_25519_ChaChaPoly_SHA256`, exactly as defined in the Noise Protocol Framework, revision 34. **[ASSUMPTION]** XX rather than IK, because a first contact does not know the responder's static key; IK can be added later as a feature.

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
- Bearer keys and shared-secret keys are not part of v0.3. **[ASSUMPTION]** Removed rather than kept behind a flag, since the signature proof covers every case.
- Two API keys MAY be valid for a node at once, for rotation.

