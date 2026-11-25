# Tasks: Trust handshake: Noise XX, certificates and API keys

Spec: [spec.md](spec.md) · Plan: [plan.md](plan.md)

Format: `- [ ] T<feature>-<seq> [P] [US<n>] (M<n>) <what> in <path>`. `[P]` = can run in parallel with the previous task.

## Phase 1: Setup

- [ ] T001-001 (M1) Add Noise.NET and NSec.Cryptography to `Directory.Packages.props` and reference them from Infrastructure in `Directory.Packages.props, src/dotnet/McpBridge.Infrastructure/McpBridge.Infrastructure.csproj`
- [ ] T001-002 [P] (M2) Add `noise-handshake` and `@noble/curves` to the core package in `src/node/packages/core/package.json`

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

## Done when

- Every FR-001-NN has a passing test that names it.
- Both stacks pass the vectors this feature owns.
- `/speckit.analyze` reports no CRITICAL or HIGH findings.
