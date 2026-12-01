# Tasks: Trust handshake: Noise XX, certificates and API keys

Spec: [spec.md](spec.md) · Plan: [plan.md](plan.md)

Format: `- [ ] T<feature>-<seq> [P] [US<n>] (M<n>) <what> in <path>`. `[P]` = can run in parallel with the previous task.

## Phase 1: Setup

- [x] T001-001 (M1) Vendor `Noise.NET` as a `ProjectReference` (ADR 0015, not a NuGet package — upstream unmaintained) and add NSec.Cryptography, referenced from Infrastructure in `src/dotnet/vendor/Noise/, Directory.Packages.props, src/dotnet/McpBridge.Infrastructure/McpBridge.Infrastructure.csproj`
- [x] T001-002 [P] (M2) Vendor a small Noise XX state machine for `Noise_XX_25519_ChaChaPoly_SHA256` over `@noble/curves`/`@noble/ciphers`/`@noble/hashes` (ADR 0016; `noise-handshake` hardcodes BLAKE2b, `@chainsafe/libp2p-noise` doesn't export its raw primitives, `node:crypto` forces an ASN.1 envelope on X25519 keys) in `src/node/vendor/noise/`

## Phase 2: Foundational

- [ ] T001-003 [P] (M1) Write tests for `CertificatePin` equality, hex formatting and constant-time compare in `tests/dotnet/McpBridge.Domain.Tests/Trust/Certificates/CertificatePinTests.cs`
- [ ] T001-004 (M1) Implement `CertificatePin`, `TrustLevel`, `TrustReason` in `src/dotnet/McpBridge.Domain/Trust/Certificates/`
- [x] T001-005 (M1) Write the identity vectors with fixed keys (generated once by C#, frozen): the eight signed inputs byte for byte, and accept and reject signatures for each scheme (FR-001-23, FR-001-25) in `testvectors/noise/`. ECDSA and RSA-PSS vectors test verification, since their signatures differ each time. The reject cases include a signature that RSA exponent 1 would accept (FR-001-29). The Ed25519 cases follow ADR 0033. Their check is `tests/dotnet/McpBridge.Infrastructure.Tests/Crypto/Signatures/IdentityVectorTests.cs`
- [ ] T001-006 (M1) Implement the `NoiseXxHandshake` wrapper: the handshake hash only after the handshake has ended, and empty payloads on node handshakes (FR-001-02). It keeps payload support for the local client handshake (ADR 0027). Correct the comments of `INoiseHandshake.cs`; in `src/dotnet/McpBridge.Infrastructure/Crypto/Noise/NoiseXxHandshake.cs`

## Phase 3: US1 Node proves identity on a hop

- [ ] T001-007 [P] [US1] (M1) Test the signed input and every scheme, accepted and rejected (FR-001-23, FR-001-25), against `testvectors/noise/` in `tests/dotnet/McpBridge.Infrastructure.Tests/Crypto/Signatures/IdentitySignatureTests.cs`
- [ ] T001-008 [US1] (M1) Implement `IdentitySigner` / `IdentityVerifier` (Ed25519, ECDSA P-256, P-384 and P-521, RSA-PSS), verifying Ed25519 as ADR 0033 says (low-order keys and `R` refused), and keys outside the RSA limits, in our own code where the library does not, in `src/dotnet/McpBridge.Infrastructure/Crypto/Signatures/`
- [ ] T001-009 [P] [US1] (M1) Define ports `IIdentityVerifier`, `ICertificateInspector` in `src/dotnet/McpBridge.Application/Trust/Ports/`
- [ ] T001-010 [US1] (M1) Implement `EvaluatePeerHandler` in the order of FR-001-24, with no user input (FR-001-27), returning `PeerAccepted`/`PeerRejected`; test that a failed certificate signature holds, counts and pins nothing; in `src/dotnet/McpBridge.Application/Trust/Certificates/EvaluatePeer/`
- [ ] T001-011 [US1] (M1) Map `IdentityPayload` <-> application DTO (anti-corruption) in `src/dotnet/McpBridge.Infrastructure/Protocol/Mapping/IdentityPayloadMapper.cs`

## Phase 4: US2 Operator sees and decides trust warnings

- [ ] T001-012 [P] [US2] (M1) Test `TrustPolicy.Evaluate` for every row of the trust table in `tests/dotnet/McpBridge.Domain.Tests/Trust/Certificates/TrustPolicyTests.cs`
- [ ] T001-013 [US2] (M1) Implement `TrustPolicy` domain service and `PeerNode` aggregate in `src/dotnet/McpBridge.Domain/Trust/Certificates/TrustPolicy.cs, src/dotnet/McpBridge.Domain/Trust/Nodes/PeerNode.cs`
- [ ] T001-014 [P] [US2] (M1) Test production profile refuses click-only acceptance in `tests/dotnet/McpBridge.Application.Tests/Trust/Certificates/AcceptTrustWarningTests.cs`
- [ ] T001-015 [US2] (M1) Implement `AcceptTrustWarningHandler` and `RejectTrustWarningHandler` in `src/dotnet/McpBridge.Application/Trust/Certificates/AcceptTrustWarning/`
- [ ] T001-016 [US2] (M1) Implement revocation checker (CRL/OCSP) with cache in `src/dotnet/McpBridge.Infrastructure/Crypto/Certificates/RevocationChecker.cs`

## Phase 5: US3 Admin issues, rotates and revokes API keys

- [ ] T001-017 [P] [US3] (M1) Test `ApiKey` validity, scope checks and the two-valid-keys rule in `tests/dotnet/McpBridge.Domain.Tests/Trust/ApiKeys/ApiKeyTests.cs`
- [ ] T001-018 [US3] (M1) Implement `ApiKey`, `ApiKeyId`, `ApiKeyScope` in `src/dotnet/McpBridge.Domain/Trust/ApiKeys/`
- [ ] T001-019 [US3] (M1) Implement `IssueApiKeyHandler` (returns private key once) and `RevokeApiKeyHandler` in `src/dotnet/McpBridge.Application/Trust/ApiKeys/`
- [ ] T001-020 [US3] (M1) Implement `SqliteApiKeyRepository` (public keys only) in `src/dotnet/McpBridge.Infrastructure/Persistence/Sqlite/Trust/SqliteApiKeyRepository.cs`

## Phase 6: Interop and hardening

- [ ] T001-021 [P] (M2) Port domain (`trust/certificates`, `trust/api-keys`) to TypeScript with the same tests in `src/node/packages/core/src/domain/trust/`
- [ ] T001-022 (M2) Pass `testvectors/noise/` in Node, and show with the default settings of `@noble/curves` that each `needs-the-cofactor`, `low-order-r` and `low-order-key` signature satisfies a looser check, which the .NET test cannot show, in `src/node/packages/core/test/infrastructure/noise-vectors.test.ts`
- [ ] T001-023 [P] (M2) Fuzz `IdentityPayload` decoding (SharpFuzz, Jazzer.js) in `tests/fuzz/`
- [ ] T001-024 (M4) External cryptographic review of handshake and payload signing in `docs/security/`
- [x] T001-025 (M1) Regression-test the vendored Noise fork against known Noise-library CVE patterns (nonce-desync-on-failed-decrypt, missing bounds checks on untrusted lengths) in `src/dotnet/vendor/Noise.Tests/SecurityHardeningTest.cs` (see ADR 0015 Security audit); every bounds check paired both sides of its boundary (valid-side success test next to the invalid-side failure test, Constitution VII) — also fixed `Rekey()`'s own missing guard (`Debug.Assert` only) to a real throw
- [x] T001-026 (M2) Validate the vendored Node Noise state machine: official cacophony vector for `Noise_XX_25519_ChaChaPoly_SHA256`, the same CVE-pattern regression tests ported from T001-025 (same fail/success pairing), and a round-trip/rekey test, in `src/node/vendor/noise/test/` (see ADR 0016)
- [x] T001-027 (M1) Recap every cipher/library used by the trust handshake across both stacks into a leveled CVE/OWASP compliance register, with a stakeholder-facing security notice per build, in `docs/security/crypto-compliance-register.md`, `docs/security/noise-dotnet.md`, `docs/security/noise-node.md` (Constitution XIII); surfaced and fixed CVE-2025-69277 exposure by bumping the `libsodium` NuGet pin 1.0.20 → 1.0.22 in `Directory.Packages.props`
- [x] T001-028 (M1) Raise an error on every failed `libsodium` call in the vendored C# fork instead of ignoring it (FR-001-13): tests for low-order keys on both sides of the boundary in `src/dotnet/vendor/Noise.Tests/SecurityHardeningTest.cs`, ignored results (CA1806) made build errors in `src/dotnet/vendor/.editorconfig`, and the file notices, vendor README, ADR 0015, compliance register and security notice updated
- [ ] T001-029 [P] (M2) Test that the Node handshake rejects the same low-order keys (FR-001-13) in `src/node/vendor/noise/test/security-hardening.test.ts`
- [x] T001-030 (M1) Keep the vendored `SetNonce` and make any call a build error (FR-001-14) in `src/dotnet/vendor/Noise/CipherState.cs`, with a test in `src/dotnet/vendor/Noise.Tests/SecurityHardeningTest.cs`, the change record, vendor README, compliance register and security notice updated
- [ ] T001-031 (M1) Add a known-answer test that proves `Rekey()` derives the new key from the correct bytes (Constitution XIII; rekey review RK-6) in `src/dotnet/vendor/Noise.Tests/SecurityHardeningTest.cs`, and the same check for Node in `src/node/vendor/noise/test/security-hardening.test.ts`, before T004-009
- [ ] T001-032 [US2] (M1) Replace the fixed 14-day expiry warning with FR-001-15 and add the operator's fixed period (FR-001-16): test both sides of each boundary first in `tests/dotnet/McpBridge.Domain.Tests/Trust/Certificates/TrustPolicyTests.cs`, then change `src/dotnet/McpBridge.Domain/Trust/Certificates/TrustPolicy.cs` and remove its `TODO(SEC-02)` marker; the Node policy (T001-021) follows the same rules
- [ ] T001-033 [US2] (M1) Rate a weak key WARN on a match with the current pin or the next pin (FR-001-17): test RSA 3072 and 2048 on both pins first in `tests/dotnet/McpBridge.Domain.Tests/Trust/Certificates/TrustPolicyTests.cs`, then change `src/dotnet/McpBridge.Domain/Trust/Certificates/TrustPolicy.cs` and remove its `TODO(SEC-03)` markers; the Node policy (T001-021) follows the same rules
- [ ] T001-034 [US2] (M1) Show the weak key warning as FR-001-18 and `contracts/weak-key-warning.md` say, with a test of each weakness type: a pending item must carry the weakness type, the key's algorithm and size or curve, what the held check applies to, and the time left on the hold, which it does not today, so change `proto/mcpbridge/v1/mcpbridge.proto` with the protocol's copy, test vectors and generated code for both stacks, then the CLI in `src/dotnet/McpBridge.Cli/` (web screens in M4)
- [ ] T001-035 [US2] (M1) Make an acceptance of a weak key cover only the held check (FR-001-19, FR-001-20): test an accepted check, a later check, a late decision, two sessions over an accepted connection and the two verifiers of one session first in `tests/dotnet/McpBridge.Application.Tests/Trust/Certificates/AcceptTrustWarningTests.cs`, then implement in `src/dotnet/McpBridge.Application/Trust/Certificates/AcceptTrustWarning/` with T001-015
- [ ] T001-036 [US2] (M1) Limit held certificate checks as FR-001-21 and FR-001-22 say: test both sides of each limit, a freed place, a peer advertising lower limits and an unproven key first in `tests/dotnet/McpBridge.Application.Tests/Trust/Certificates/TrustHoldLimitTests.cs`, then implement in `src/dotnet/McpBridge.Application/Trust/Certificates/HoldPendingCheck/` as the verifier's own settings, outside `TransportLimits` and `Hello`, with the new log event in `src/dotnet/McpBridge.Domain/Operations/Logging/LogEventName.cs`
- [ ] T001-037 [US2] (M1) Require the fingerprint for a key below policy in every profile (FR-001-06, FR-006-07): test in both profiles a click, a wrong fingerprint and the correct one, and a click on an acceptable key in Development, first in `tests/dotnet/McpBridge.Application.Tests/Trust/Certificates/AcceptTrustWarningTests.cs`, then enforce it in `src/dotnet/McpBridge.Application/Trust/Certificates/AcceptTrustWarning/` (the shared Admin service), and correct the comment on `typed_fingerprint` in `proto/mcpbridge/v1/mcpbridge.proto` and its protocol copy
- [ ] T001-038 [US2] (M1) Accept ECDSA P-384 and P-521 and tell the curves apart (FR-001-05): test P-224, P-256, P-384, P-521 and another curve first in `tests/dotnet/McpBridge.Domain.Tests/Trust/Certificates/TrustPolicyTests.cs`, then name the curve in `src/dotnet/McpBridge.Domain/Trust/Certificates/CertificateFacts.cs` and rate it in `TrustPolicy.cs`; the Node policy (T001-021) follows the same rules, and signature verification follows T001-008 (FR-001-25). How keys outside the policy are rated is T001-053

## Phase 7: Node parity

Node application and infrastructure work that [plan.md](plan.md#node-parity) maps. T001-021 ports the domain. Paths named `core/` are under `src/node/packages/core/`. Each task writes its tests first, on both sides of each boundary.

### Can be built now

- [ ] T001-039 (M2) Make the architecture test fail when domain or application code imports `@mcpbridge/protocol`, `@mcpbridge/vendor-noise` or a cryptography package (Constitution V) in `src/node/packages/core/test/architecture.test.ts`
- [ ] T001-040 [P] [US2] (M2) Decide how Node 22 validates chains and checks CRL and OCSP (FR-001-03, FR-001-08): try the candidates on Node 22, check each licence, and record the choice in `specs/001-trust-handshake/plan.md` and `docs/security/crypto-compliance-register.md`; report to the owner if none is suitable
- [ ] T001-041 [US1] (M2) Fill certificate facts, with the pin, SAN node and deployment ids and the key type, size or curve (FR-001-03, FR-001-04, FR-001-05): test a matching and a different deployment, a missing SAN and the curve cases first in `core/test/infrastructure/crypto/certificates/certificate-inspector.test.ts`, then add the port in `core/src/application/trust/ports.ts` and implement `core/src/infrastructure/crypto/certificates/certificate-inspector.ts`; after T001-021 and T001-040
- [ ] T001-042 [US2] (M2) Implement the revocation checker with its cache (FR-001-08): test good, revoked, unreachable and a CRL past its next update first in `core/test/infrastructure/crypto/certificates/revocation-checker.test.ts`, then implement `core/src/infrastructure/crypto/certificates/revocation-checker.ts`; after T001-040
- [ ] T001-043 [US3] (M2) Implement issuing and revoking API keys (FR-001-09, FR-001-10, FR-001-11): test the private key returned once, only the public key saved, the second and third key, a revoked key, a low-order public key and one equal to the certificate key (FR-001-23, FR-001-25) first in `core/test/application/trust/api-keys/`, then implement `core/src/application/trust/api-keys/issue-api-key/` and `revoke-api-key/` per `contracts/node-trust-ports.ts`; after T001-021; must not ship before the audit port carries a signature
- [ ] T001-044 [US3] (M2) Implement the Node API key repository, public keys only (FR-001-09): test that no private key reaches the database first, then implement `core/src/infrastructure/persistence/sqlite/trust/sqlite-api-key-repository.ts`; after T001-043 and T007-010
- [ ] T001-045 [US2] (M2) Implement held checks and their limits (FR-001-20, FR-001-21, FR-001-22): test both sides of each limit and of the setting ranges, a freed place, expiry and a refused count first in `core/test/domain/trust/certificates/trust-holds.test.ts`, then implement `core/src/domain/trust/certificates/trust-holds.ts` and `core/src/application/trust/certificates/hold-pending-check/`, outside the transport limits; after T001-021
- [ ] T001-046 [US2] (M2) Implement accepting and rejecting a warning (FR-001-06, FR-001-07, FR-001-18, FR-001-19): test a click, a wrong and a correct fingerprint in both profiles, a weak key, a late decision, a later check and the stored pin and log entries first in `core/test/application/trust/certificates/accept-trust-warning/`, then implement `core/src/application/trust/certificates/accept-trust-warning/`; after T001-045; must not ship before the audit port carries a signature

### Identity (ADR 0030)

These follow [ADR 0030](../../docs/adr/0030-node-identity-after-the-noise-handshake.md), accepted on 2026-12-01. Each waits only for what it names.

- [ ] T001-047 [US1] (M2) Wrap the Node handshake for `Noise_XX_25519_ChaChaPoly_SHA256` (FR-001-01, FR-001-02, FR-001-13): empty payloads on node handshakes (the local client handshake of ADR 0027 keeps its payloads), no fixed ephemeral key, no handshake hash before the handshake has ended, and a handshake discarded after any error, in `core/src/infrastructure/crypto/noise/noise-xx-handshake.ts`
- [ ] T001-048 [US1] (M2) **Blocked (after T001-005).** Sign and verify identities (FR-001-23, FR-001-25), passing the shared accept and reject vectors and verifying what C# signs, with Ed25519 verified as ADR 0033 says: `node:crypto` plus our own refusal of low-order keys and `R`, since `node:crypto` on Node 22 accepts some, and not `@noble/curves`, which uses the cofactor, in `core/src/infrastructure/crypto/signatures/`
- [ ] T001-049 [US1] (M2) Map the identity payload to the application type, which has no user field (FR-001-02, FR-001-27), in `core/src/infrastructure/protocol/mapping/identity-payload-mapper.ts`
- [ ] T001-050 [US1] (M2) **Blocked (after T001-041, T001-042 and T001-047 to T001-049).** Evaluate a peer in the order of FR-001-24, with no user input (FR-001-03, FR-001-27), in `core/src/application/trust/certificates/evaluate-peer/`

## Phase 8: Identity after the handshake (ADR 0030, ADR 0031)

Each task writes its tests first, on both sides of each boundary.

- [ ] T001-051 [US1] (M1) Exchange identities after the handshake (FR-001-02, FR-001-28): test the order, an early `HandshakeResult`, any other message, an identity message that is too large, each wait on both sides of its limit and no application data before both pass first in `tests/dotnet/McpBridge.Application.Tests/Channel/Connections/ExchangeIdentity/`, then implement `src/dotnet/McpBridge.Application/Channel/Connections/ExchangeIdentity/`; after T001-006 and T001-010
- [ ] T001-052 [US3] (M1) Refuse a low-order Ed25519 API public key in any of its 14 encodings (ADR 0033), and one equal to the owner's certificate key, at enrolment (FR-001-23, FR-001-25): test refused and ordinary keys first in `tests/dotnet/McpBridge.Domain.Tests/Trust/ApiKeys/ApiKeyTests.cs`, then change `src/dotnet/McpBridge.Domain/Trust/ApiKeys/ApiKey.cs`; the Node rule is part of T001-043
- [ ] T001-053 [US2] (M1) Rate keys as FR-001-26 says: test RSA 2048 as WARN, and P-224 and secp256k1 as REJECT with the log content, first in `tests/dotnet/McpBridge.Domain.Tests/Trust/Certificates/TrustPolicyTests.cs`, then change `src/dotnet/McpBridge.Domain/Trust/Certificates/TrustPolicy.cs`; the Node policy (T001-021) follows the same rules
- [ ] T001-054 [US1] (M1) Keep users out of node authentication (FR-001-27): make the architecture test fail when node trust or channel code depends on user validation code, in `tests/dotnet/McpBridge.Architecture.Tests/`; the Node check is added with T001-039
- [ ] T001-055 [US1] (M2) Exchange identities after the handshake in Node (FR-001-28), with the tests of T001-051, after T001-047 and T001-050, in `core/src/application/channel/connections/exchange-identity/`
- [ ] T001-056 [US1] (M1) Apply the RSA key limits (FR-001-29): test both sides of each size and exponent limit, exponent 1, a chain with one key outside the limits and that no signature was verified with a sent key first in `tests/dotnet/McpBridge.Domain.Tests/Trust/Certificates/TrustPolicyTests.cs` and `tests/dotnet/McpBridge.Application.Tests/Trust/Certificates/`, then add the exponent and chain keys to `src/dotnet/McpBridge.Domain/Trust/Certificates/CertificateFacts.cs` and check them in `TrustPolicy.cs` and in `src/dotnet/McpBridge.Application/Trust/Certificates/EvaluatePeer/`, before T001-010 verifies any signature; the Node rule is part of T001-021, T001-041 and T001-050

## Node parity coverage

This table covers the Node parity work only.

| Requirement | Node tasks |
|---|---|
| FR-001-01 | T001-002, T001-022, T001-047 |
| FR-001-02 | T001-047, T001-049, T001-055 |
| FR-001-03 | T001-021, T001-040, T001-041, T001-050 |
| FR-001-04, FR-001-05 | T001-021, T001-041 |
| FR-001-06, FR-001-07, FR-001-18, FR-001-19 | T001-046 |
| FR-001-08 | T001-040, T001-042 |
| FR-001-09 | T001-021, T001-043, T001-044 |
| FR-001-10, FR-001-11 | T001-021, T001-043 |
| FR-001-13 | T001-029, T001-047 |
| FR-001-14 | Not applicable: Node has no operation that sets the nonce |
| FR-001-15, FR-001-16, FR-001-17 | T001-021, with the rules of T001-032 and T001-033 |
| FR-001-20, FR-001-21, FR-001-22 | T001-045 |
| FR-001-23, FR-001-25 | T001-043, T001-048 |
| FR-001-24 | T001-050 |
| FR-001-26 | T001-021, with the rules of T001-053 |
| FR-001-27 | T001-039, T001-049, T001-050 |
| FR-001-28 | T001-055 |
| FR-001-29 | T001-021, T001-041, T001-050 |
| FR-001-12 | No task in either stack; not part of this change |

## Done when

- Every FR-001-NN has a passing test that names it.
- Both stacks pass the vectors this feature owns.
- `/speckit.analyze` reports no CRITICAL or HIGH findings.
