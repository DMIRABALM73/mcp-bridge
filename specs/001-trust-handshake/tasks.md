# Tasks: Trust handshake: Noise XX, certificates and API keys

Spec: [spec.md](spec.md) · Plan: [plan.md](plan.md)

Format: `- [ ] T<feature>-<seq> [P] [US<n>] (M<n>) <what> in <path>`. `[P]` = can run in parallel with the previous task.

## Phase 1: Setup

- [x] T001-001 (M1) Vendor `Noise.NET` as a `ProjectReference` (ADR 0015, not a NuGet package — upstream unmaintained) and add NSec.Cryptography, referenced from Infrastructure in `src/dotnet/vendor/Noise/, Directory.Packages.props, src/dotnet/McpBridge.Infrastructure/McpBridge.Infrastructure.csproj`
- [x] T001-002 [P] (M2) Vendor a small Noise XX state machine for `Noise_XX_25519_ChaChaPoly_SHA256` over `@noble/curves`/`@noble/ciphers`/`@noble/hashes` (ADR 0016; `noise-handshake` hardcodes BLAKE2b, `@chainsafe/libp2p-noise` doesn't export its raw primitives, `node:crypto` forces an ASN.1 envelope on X25519 keys) in `src/node/vendor/noise/`

## Phase 2: Foundational

- [ ] T001-003 [P] (M1) Write tests for `CertificatePin` equality, hex formatting and constant-time compare in `tests/dotnet/McpBridge.Domain.Tests/Trust/Certificates/CertificatePinTests.cs`
- [ ] T001-004 (M1) Implement `CertificatePin`, `TrustLevel`, `TrustReason` in `src/dotnet/McpBridge.Domain/Trust/Certificates/`
- [ ] T001-005 (M1) Write the Noise XX identity vectors with fixed keys (generated once by C#, frozen) in `testvectors/noise/`
- [ ] T001-006 (M1) Implement `NoiseXxHandshake` wrapper exposing handshake hash and payload hooks in `src/dotnet/McpBridge.Infrastructure/Crypto/Noise/NoiseXxHandshake.cs`

## Phase 3: US1 Node proves identity on a hop

- [ ] T001-007 [P] [US1] (M1) Test signature input building and label separation in `tests/dotnet/McpBridge.Infrastructure.Tests/Crypto/Signatures/IdentitySignatureTests.cs`
- [ ] T001-008 [US1] (M1) Implement `IdentitySigner` / `IdentityVerifier` (Ed25519, ECDSA P-256, P-384 and P-521, RSA 3072) in `src/dotnet/McpBridge.Infrastructure/Crypto/Signatures/`
- [ ] T001-009 [P] [US1] (M1) Define ports `IIdentityVerifier`, `ICertificateInspector` in `src/dotnet/McpBridge.Application/Trust/Ports/`
- [ ] T001-010 [US1] (M1) Implement `EvaluatePeerHandler` (rate cert, verify both signatures, return `PeerAccepted`/`PeerRejected`) in `src/dotnet/McpBridge.Application/Trust/Certificates/EvaluatePeer/`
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
- [ ] T001-022 (M2) Pass `testvectors/noise/` in Node in `src/node/packages/core/test/infrastructure/noise-vectors.test.ts`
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
- [ ] T001-033 [US2] (M1) Rate a weak key WARN on a match with the current pin or the next pin (FR-001-17): test RSA 3072 and below on both pins first in `tests/dotnet/McpBridge.Domain.Tests/Trust/Certificates/TrustPolicyTests.cs`, then change `src/dotnet/McpBridge.Domain/Trust/Certificates/TrustPolicy.cs` and remove its `TODO(SEC-03)` markers; the Node policy (T001-021) follows the same rules
- [ ] T001-034 [US2] (M1) Show the weak key warning as FR-001-18 and `contracts/weak-key-warning.md` say, with a test of each weakness type: a pending item must carry the weakness type, the key's algorithm and size or curve, what the held check applies to, and the time left on the hold, which it does not today, so change `proto/mcpbridge/v1/mcpbridge.proto` with the protocol's copy, test vectors and generated code for both stacks, then the CLI in `src/dotnet/McpBridge.Cli/` (web screens in M4)
- [ ] T001-035 [US2] (M1) Make an acceptance of a weak key cover only the held check (FR-001-19, FR-001-20): test an accepted check, a later check, a late decision, two sessions over an accepted connection and the two verifiers of one session first in `tests/dotnet/McpBridge.Application.Tests/Trust/Certificates/AcceptTrustWarningTests.cs`, then implement in `src/dotnet/McpBridge.Application/Trust/Certificates/AcceptTrustWarning/` with T001-015
- [ ] T001-036 [US2] (M1) Limit held certificate checks as FR-001-21 and FR-001-22 say: test both sides of each limit, a freed place, a peer advertising lower limits and an unproven key first in `tests/dotnet/McpBridge.Application.Tests/Trust/Certificates/TrustHoldLimitTests.cs`, then implement in `src/dotnet/McpBridge.Application/Trust/Certificates/HoldPendingCheck/` as the verifier's own settings, outside `TransportLimits` and `Hello`, with the new log event in `src/dotnet/McpBridge.Domain/Operations/Logging/LogEventName.cs`
- [ ] T001-037 [US2] (M1) Require the fingerprint for a key below policy in every profile (FR-001-06, FR-006-07): test in both profiles a click, a wrong fingerprint and the correct one, and a click on an acceptable key in Development, first in `tests/dotnet/McpBridge.Application.Tests/Trust/Certificates/AcceptTrustWarningTests.cs`, then enforce it in `src/dotnet/McpBridge.Application/Trust/Certificates/AcceptTrustWarning/` (the shared Admin service), and correct the comment on `typed_fingerprint` in `proto/mcpbridge/v1/mcpbridge.proto` and its protocol copy
- [ ] T001-038 [US2] (M1) Accept ECDSA P-384 and P-521 and tell the curves apart (FR-001-05): test P-224, P-256, P-384, P-521 and another curve first in `tests/dotnet/McpBridge.Domain.Tests/Trust/Certificates/TrustPolicyTests.cs`, then name the curve in `src/dotnet/McpBridge.Domain/Trust/Certificates/CertificateFacts.cs` and rate it in `TrustPolicy.cs`; the Node policy (T001-021) follows the same rules, and signature verification follows T001-008 once the signature schemes are settled

## Done when

- Every FR-001-NN has a passing test that names it.
- Both stacks pass the vectors this feature owns.
- `/speckit.analyze` reports no CRITICAL or HIGH findings.
