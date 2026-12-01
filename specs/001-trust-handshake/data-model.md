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

`Level` + `Reasons[]` (SelfSigned, UnknownCa, ExpiresSoon, WeakKey, PinRotated). Produced by the domain service `TrustPolicy.Evaluate(CertificateFacts, PeerNode?, now)`; `CertificateFacts` is a plain record filled by Infrastructure (chain ok, root kind, not-before, not-after, key algorithm and size, revoked).

## ApiKey (aggregate root, Trust)

| Field | Type | Rule |
|---|---|---|
| Id | `ApiKeyId` | `ak_` + 26 base32 characters |
| Owner | `NodeId` | |
| PublicKey | 32 bytes Ed25519 | Never the private key |
| Scopes | set of `ApiKeyScope` | connect, publish, subscribe, admin |
| ValidFrom / ValidUntil | instants | `ValidUntil` > `ValidFrom` |
| RevokedAt | instant? | Once set, never cleared |

Invariants: at most two keys per owner are valid at any instant. `IsUsableAt(now, scope)` is true only if not revoked, inside validity and the scope is present.

Events: `ApiKeyIssued`, `ApiKeyRevoked`.
