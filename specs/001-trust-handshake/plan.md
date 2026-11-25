# Plan: Trust handshake: Noise XX, certificates and API keys

Spec: [spec.md](spec.md) · Milestone: M1 (C#), M2 (Node) · Stacks: C# (.NET 10), TypeScript (Node 22)

## Summary

Implements FR-001-01 to FR-001-12 in the Trust, Channel context(s). Domain rules are written once per stack with identical tests; wire behaviour is pinned by `testvectors/`.

## Constitution check

| Principle | Complies | Notes |
|---|---|---|
| I. Spec first | yes |  |
| II. Trust is cryptographic | yes | Identity only from Noise + identity payload |
| III. The bridge cannot read | yes | No payload access in bridge paths |
| IV. Humans decide | yes |  |
| V. DDD boundaries | yes |  |
| VI. Layered-feature structure | yes | See mapping below |
| VII. One wire, two stacks | yes | Vectors listed in tasks |
| VIII. Test first | yes |  |
| IX. Observable without leaking | yes |  |
| X. Honest about guesses | yes |  |

## Context and layer mapping

| Requirement | Context | Layer | C# location | TypeScript location |
|---|---|---|---|---|
| FR-001-01, 02 | Channel | Infrastructure | `src/dotnet/McpBridge.Infrastructure/Crypto/Noise/` | `src/node/packages/core/src/infrastructure/crypto/noise/` |
| FR-001-02 | Trust | Application | `src/dotnet/McpBridge.Application/Trust/Certificates/EvaluatePeer/` | `src/node/packages/core/src/application/trust/certificates/evaluate-peer/` |
| FR-001-03..05 | Trust | Domain | `src/dotnet/McpBridge.Domain/Trust/Certificates/` | `src/node/packages/core/src/domain/trust/certificates/` |
| FR-001-06, 07 | Trust | Application | `src/dotnet/McpBridge.Application/Trust/Certificates/AcceptTrustWarning/` | `src/node/packages/core/src/application/trust/certificates/accept-trust-warning/` |
| FR-001-08 | Trust | Infrastructure | `src/dotnet/McpBridge.Infrastructure/Crypto/Certificates/RevocationChecker.cs` | `src/node/packages/core/src/infrastructure/crypto/certificates/` |
| FR-001-09..11 | Trust | Domain + Application | `src/dotnet/McpBridge.Domain/Trust/ApiKeys/, src/dotnet/McpBridge.Application/Trust/ApiKeys/IssueApiKey/, RevokeApiKey/` | `src/node/packages/core/src/domain/trust/api-keys/, src/node/packages/core/src/application/trust/api-keys/` |
| FR-001-12 | Trust | Domain | `src/dotnet/McpBridge.Domain/Trust/Certificates/TrustPolicy.cs` | `src/node/packages/core/src/domain/trust/certificates/trust-policy.ts` |

## Data model

See [data-model.md](data-model.md).

## Contracts

- [contracts/identity-payload.md](contracts/identity-payload.md)

## Research and decisions

| Topic | Decision | Why | Alternatives |
|---|---|---|---|
| Noise library (C#) | `Noise.NET` 1.0.0 [ASSUMPTION] | Implements XX with ChaChaPoly/SHA256 and exposes the handshake hash | Hand-written (forbidden), libsodium bindings |
| Signatures (C#) | `NSec.Cryptography` (Ed25519); `System.Security.Cryptography` for ECDSA/RSA chains | Maintained, constant-time | BouncyCastle |
| Noise and Ed25519 (Node) | `noise-handshake` + `@noble/curves` [ASSUMPTION] | Pure JS, works on shared hosts without native modules | `@chainsafe/libp2p-noise` primitives |
| Certificate parsing (Node) | `node:crypto` `X509Certificate` | Built in, no native add-on | `@peculiar/x509` |

## Risks

- Library choices marked [ASSUMPTION] are confirmed in the M1 spike week; a change updates this plan and `Directory.Packages.props` / `package.json` together.
