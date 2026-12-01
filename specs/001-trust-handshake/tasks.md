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
- [ ] T001-008 [US1] (M1) Implement `IdentitySigner` / `IdentityVerifier` (Ed25519, ECDSA P-256, RSA 3072) in `src/dotnet/McpBridge.Infrastructure/Crypto/Signatures/`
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

## Done when

- Every FR-001-NN has a passing test that names it.
- Both stacks pass the vectors this feature owns.
- `/speckit.analyze` reports no CRITICAL or HIGH findings.
