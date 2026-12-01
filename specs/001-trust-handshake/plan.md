# Plan: Trust handshake: Noise XX, certificates and API keys

Spec: [spec.md](spec.md) · Milestone: M1 (C#), M2 (Node) · Stacks: C# (.NET 10, .NET 11), TypeScript (Node 22)

## Summary

Implements FR-001-01 to FR-001-12 in the Trust, Channel context(s). Domain rules are written once per stack with identical tests; wire behaviour is pinned by `testvectors/`.

## Constitution check

| Principle | Complies | Notes |
|---|---|---|
| I. Spec first | yes |  |
| II. Trust is cryptographic | yes | Identity only from Noise + identity payload |
| III. The bridge cannot read | yes | No payload access in bridge paths |
| IV. Humans decide | yes |  |
| V. Domain-driven, layered and traceable structure | yes | See mapping below |
| VI. One wire, two stacks | yes | Vectors listed in tasks |
| VII. Test first | yes |  |
| VIII. Observable without leaking | yes |  |
| IX. Honest about guesses | yes |  |
| X. Comments and documentation earn their place | yes |  |
| XI. Clean by default, never clever | yes |  |
| XII. Formal, named standards; never a guessed one | yes |  |
| XIII. Vendoring is a last resort, and it's never silent | yes | `src/dotnet/vendor/Noise/` (ADR 0015) and `src/node/vendor/noise/` (ADR 0016); both MIT-license-verified, both security-audited with regression tests, both tracked in `docs/security/crypto-compliance-register.md` with their own stakeholder notice (`docs/security/noise-dotnet.md`, `docs/security/noise-node.md`) |
| XIV. Agnostic by design: products are references, never targets | yes |  |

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
| Noise library (C#) | **Settled** ([ADR 0015](../../docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md)): vendor and retarget `Noise.NET` (Metalnem/noise) to `net10.0` in-repo at `src/dotnet/vendor/Noise/`, as a `ProjectReference`, not a NuGet package | Upstream NuGet is unmaintained since 2018-05-30 (revision 33); `Torann` and `HeroCrypt` had no confirmed track record. The retarget needed one real fix (an `unchecked` cast in a test) and passes upstream's own cacophony/multipsk/fallback vectors unmodified — verified 2026-11-25, not assumed | `Torann`, `HeroCrypt` (both unproven, not ruled out for a future ADR), hand-written primitives (forbidden), libsodium bindings directly (this fork already calls libsodium) |
| Signatures (C#) | `NSec.Cryptography` (Ed25519); `System.Security.Cryptography` for ECDSA/RSA chains | Maintained, constant-time | BouncyCastle |
| Noise and Ed25519 (Node) | **Settled** ([ADR 0016](../../docs/adr/0016-vendor-noise-xx-for-node-over-noble.md)): vendor a hand-written `XX`-only state machine at `src/node/vendor/noise/` (`@mcpbridge/vendor-noise`), over `@noble/curves`/`@noble/ciphers`/`@noble/hashes` | Neither npm candidate was usable: `noise-handshake` v4.2.1 hardcodes BLAKE2b, not SHA256 (cannot interop at all). `@chainsafe/libp2p-noise` v17.0.0 has the exact right cipher suite internally but its raw XX primitives aren't in its public `exports`. `node:crypto` has all three primitives but forces X25519 keys through a fixed-offset ASN.1 envelope instead of raw bytes. Verified 2026-11-26: official cacophony vector byte-exact, CVE-pattern regression tests ported from the C# fork, round-trip test — 16 tests passing. The own state machine is a temporary exception until a suitable library exists | `noise-handshake`, `@chainsafe/libp2p-noise` internals via unexported path (unsupported), `node:crypto` (ASN.1 ceremony, not ruled out for other uses), hand-written primitives (forbidden) |
| Certificate parsing (Node) | `node:crypto` `X509Certificate` | Built in, no native add-on | `@peculiar/x509` |

## Risks

- A library change updates this plan and `Directory.Packages.props` / `package.json` together.
- The C# Noise library is now settled as a vendored fork (ADR 0015), not an open spike item; the remaining risk is upstream drift — re-evaluate if Metalnem/noise, `Torann` or `HeroCrypt` matures enough to drop the fork.
- The Node handshake state machine is the project's own code with no external review yet (T001-024). It is temporary: check at each release for a suitable maintained library (ADR 0016, "When this ends").
