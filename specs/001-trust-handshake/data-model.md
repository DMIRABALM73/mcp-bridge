# Data model: Trust handshake: Noise XX, certificates and API keys

## PeerNode (aggregate root, Trust)

| Field | Type | Rule |
|---|---|---|
| NodeId | `NodeId` (SharedKernel) | From certificate SAN URI `mcpbridge://<deployment>/<node>` [ASSUMPTION] |
| DeploymentId | `DeploymentId` | Must equal the verifier's deployment |
| Role | `NodeRole` (Emcpc, Emcpb, Lmcpc) | |
| CurrentPin | `CertificatePin?` | Set on first acceptance |
| NextPin | `CertificatePin?` | Set by a signed rotation notice |
| TrustLevel | `TrustLevel` | Last rating |

Invariants: a pin change without `NextPin` matching rates REJECT. `AcceptWarning(fingerprint, operator, profile)` fails under Production unless the typed fingerprint equals the presented one.

Events: `PeerPinned`, `TrustWarningAccepted`, `TrustWarningRejected`, `PeerRejected`.

## CertificatePin (value object)

`Sha256(SubjectPublicKeyInfo)`, 32 bytes, compared in constant time; printed as 64 hex characters in groups of 4.

## TrustDecision (value object)

`Level` + `Reasons[]` (SelfSigned, UnknownCa, ExpiresSoon, WeakKey, PinRotated). Produced by the domain service `TrustPolicy.Evaluate(CertificateFacts, PeerNode?, now)`; `CertificateFacts` is a plain record filled by Infrastructure (chain ok, root kind, not-before, not-after, key algorithm and size, the RSA public exponent, the other chain certificates' keys, revoked).

## TrustHolds (aggregate root, Trust; in memory) [ASSUMPTION] on the names

The certificate checks that one verifier holds for an operator decision. It is not stored.

| Field of a HeldTrustCheck | Rule |
|---|---|
| CheckId | Unique for each held check |
| NodeId, Pin | The peer that is held |
| Leg | Hop or end-to-end |
| Target | The node connection, or a session by its alias and endpoint (FR-001-20) |
| Reasons, key facts | The key's algorithm and size or curve, for the warning (FR-001-18) |
| ExpiresAt | At most 60 s after the check is held (FR-001-06) |

Invariants:

- Counted live checks stay within both limits: per peer certificate key (default 4) and in total (default 32), each from 1 to 1 024. The limits are the verifier's own settings, which no peer can change (FR-001-21).
- A check is held only after the peer has proven it holds the certificate key (FR-001-21). The caller supplies that fact.
- A check over a limit is refused as pending trust, logged and counted, with no alert of its own (FR-001-22).
- A decision applies to one check only. It accepts nothing once the check has ended or expired (FR-001-19, FR-001-20).
- An ended, expired or decided check frees its place at once.

Events: `TrustCheckHeld`, `TrustCheckRefusedForLimit`, `TrustCheckEnded`.

## ApiKey (aggregate root, Trust)

| Field | Type | Rule |
|---|---|---|
| Id | `ApiKeyId` | `ak_` + 26 base32 characters |
| Owner | `NodeId` | |
| PublicKey | 32 bytes Ed25519 | Never the private key |
| Scopes | set of `ApiKeyScope` | connect, publish, subscribe, admin |
| ValidFrom / ValidUntil | instants | `ValidUntil` > `ValidFrom` |
| RevokedAt | instant? | Once set, never cleared |

Invariants: the public key is not of low order and differs from the owner's certificate key (FR-001-23, FR-001-25). At most two keys per owner are valid at any instant. `IsUsableAt(now, scope)` is true only if not revoked, inside validity and the scope is present.

Events: `ApiKeyIssued`, `ApiKeyRevoked`.
