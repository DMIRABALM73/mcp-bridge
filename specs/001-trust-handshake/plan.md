# Plan: Trust handshake: Noise XX, certificates and API keys

Spec: [spec.md](spec.md) · Milestone: M1 (C#), M2 (Node) · Stacks: C# (.NET 10, .NET 11), TypeScript (Node 22)

## Summary

Implements FR-001-01 to FR-001-29 in the Trust and Channel contexts. Domain rules are written once per stack with identical tests; wire behaviour is pinned by `testvectors/`.

The task list ported only the Node domain and the handshake vectors, although this plan maps Node application and infrastructure code too. [Node parity](#node-parity) closes that gap. Part of it can be built now. The part that depends on how identity is proven follows [ADR 0030](../../docs/adr/0030-node-identity-after-the-noise-handshake.md), accepted on 2026-12-01. RSA keys follow the limits of [ADR 0032](../../docs/adr/0032-rsa-keys-have-size-and-exponent-limits.md), accepted the same day. The earlier design could not be built ([analysis](../../docs/security/identity-signature-analysis.md)).

## Constitution check

"Gated" means that the plan breaks no rule only because the named work stays blocked. It is not a pass for that work.

| Principle | Complies | Notes |
|---|---|---|
| I. Spec first | yes | New tasks cite existing requirements |
| II. Trust is cryptographic | yes | The identity design follows Constitution 2.12.0 and ADR 0030. Nothing is built yet |
| III. The bridge cannot read | yes | No payload access in bridge paths |
| IV. Humans decide | **gated** | Every decision must be signed. The audit port has no signature (change guide SEC-08, B-3). Warning decisions and API key issue and revoke must not ship until it has one. Multi-factor sign-in belongs to spec 006 |
| V. Domain-driven, layered and traceable structure | yes | See mapping below. The Node architecture test does not yet stop domain or application code from importing the protocol or cryptography packages; T001-039 adds that |
| VI. One wire, two stacks | yes | The Node parity tasks are planned here. No interop claim before the shared vectors pass (T001-005, T001-022) |
| VII. Test first | yes | Each Node task writes its tests first, both sides of each boundary. Payload fuzzing is T001-023 |
| VIII. Observable without leaking | yes | Log and audit metadata only, never keys |
| IX. Honest about guesses | yes | Guesses are marked **[ASSUMPTION]** here and in the spec |
| X. Comments and documentation earn their place | yes | |
| XI. Clean by default, never clever | yes | No port is defined ahead of a blocked design |
| XII. Formal, named standards; never a guessed one | yes | Signature schemes are fixed (FR-001-25). The list of holdable weak curves is open and empty |
| XIII. Vendoring is a last resort, and it's never silent | yes | `src/dotnet/vendor/Noise/` (ADR 0015) and `src/node/vendor/noise/` (ADR 0016), tracked in the compliance register with their security notices. A new Node certificate or signature library needs a register entry and a licence check before use |
| XIV. Agnostic by design: products are references, never targets | yes | |

## Context and layer mapping

TypeScript paths are under `src/node/packages/core/src/`. C# paths are under `src/dotnet/`.

| Requirement | Context | Layer | C# location | TypeScript location |
|---|---|---|---|---|
| FR-001-01, 02, 13 | Channel | Infrastructure | `McpBridge.Infrastructure/Crypto/Noise/` | `infrastructure/crypto/noise/` |
| FR-001-02 | Trust | Application | `McpBridge.Application/Trust/Certificates/EvaluatePeer/` | `application/trust/certificates/evaluate-peer/` |
| FR-001-02 | Trust | Infrastructure | `McpBridge.Infrastructure/Crypto/Signatures/`, `Protocol/Mapping/` | `infrastructure/crypto/signatures/`, `infrastructure/protocol/mapping/` |
| FR-001-03..05, 12, 15..17 | Trust | Domain | `McpBridge.Domain/Trust/Certificates/` | `domain/trust/certificates/` |
| FR-001-03..05 | Trust | Infrastructure | `McpBridge.Infrastructure/Crypto/Certificates/` | `infrastructure/crypto/certificates/` |
| FR-001-06, 07, 19 | Trust | Application | `McpBridge.Application/Trust/Certificates/AcceptTrustWarning/` | `application/trust/certificates/accept-trust-warning/` |
| FR-001-18 | Trust, Operations | Application, Hosts | Pending item and `McpBridge.Cli/` (T001-034) | Pending item here; the Node command surface is spec 006 (T006-008) |
| FR-001-20..22 | Trust | Domain + Application | `McpBridge.Domain/Trust/Certificates/`, `McpBridge.Application/Trust/Certificates/HoldPendingCheck/` | `domain/trust/certificates/`, `application/trust/certificates/hold-pending-check/` |
| FR-001-08 | Trust | Infrastructure | `McpBridge.Infrastructure/Crypto/Certificates/RevocationChecker.cs` | `infrastructure/crypto/certificates/` |
| FR-001-09..11 | Trust | Domain + Application | `McpBridge.Domain/Trust/ApiKeys/`, `McpBridge.Application/Trust/ApiKeys/` | `domain/trust/api-keys/`, `application/trust/api-keys/` |
| FR-001-09 | Trust | Infrastructure | `McpBridge.Infrastructure/Persistence/Sqlite/Trust/` | `infrastructure/persistence/sqlite/trust/` |
| FR-001-14 | Channel | Copied library | `vendor/Noise/` | Not applicable: the Node cipher state has no operation that sets the nonce |
| FR-001-23, 25 | Trust | Infrastructure | `McpBridge.Infrastructure/Crypto/Signatures/` | `infrastructure/crypto/signatures/` |
| FR-001-23, 25 | Trust | Domain + Application (enrolment) | `McpBridge.Domain/Trust/ApiKeys/`, `McpBridge.Application/Trust/ApiKeys/` | `domain/trust/api-keys/`, `application/trust/api-keys/` |
| FR-001-24, 27 | Trust | Application | `McpBridge.Application/Trust/Certificates/EvaluatePeer/` | `application/trust/certificates/evaluate-peer/` |
| FR-001-26 | Trust | Domain | `McpBridge.Domain/Trust/Certificates/` | `domain/trust/certificates/` |
| FR-001-29 | Trust | Domain (the limits), Application and Infrastructure (when they are checked) | `McpBridge.Domain/Trust/Certificates/`, `McpBridge.Application/Trust/Certificates/EvaluatePeer/`, `McpBridge.Infrastructure/Crypto/Certificates/` | `domain/trust/certificates/`, `application/trust/certificates/evaluate-peer/`, `infrastructure/crypto/certificates/` |
| FR-001-28 | Channel | Application | `McpBridge.Application/Channel/Connections/ExchangeIdentity/` | `application/channel/connections/exchange-identity/` |

`src/node/CLAUDE.md` describes `core` as domain and application. `core` already holds shared infrastructure too, and this plan keeps shared adapters there. **[ASSUMPTION]**

## Node parity

| Part | Requirements | Tasks | State |
|---|---|---|---|
| Domain (already planned) | FR-001-03..05, 09, 10, 15..17 | T001-021 | Can be built |
| Layer guard | Constitution V | T001-039 | Can be built |
| Certificate library research | FR-001-03, 08 | T001-040 | Can be done |
| Certificate facts | FR-001-03..05 | T001-041 | After T001-021 and T001-040 |
| Revocation | FR-001-08 | T001-042 | After T001-040 |
| API key issue, revoke and storage | FR-001-09..11 | T001-043, T001-044 | Can be built; release waits for signed audit |
| Held checks and their limits | FR-001-20..22 | T001-045 | Can be built |
| Warning decisions | FR-001-06, 07, 18, 19 | T001-046 | Can be built; release waits for signed audit |
| Handshake wrapper | FR-001-01, 02, 13 | T001-047 | Can be built |
| Identity signatures | FR-001-23, 25 | T001-048 | After T001-005 |
| Payload mapping | FR-001-02, 27 | T001-049 | Can be built |
| Peer evaluation | FR-001-03, 24, 27 | T001-050 | After T001-041, T001-042 and T001-047 to T001-049 |
| Identity exchange | FR-001-28 | T001-055 | After T001-047 and T001-050 |

ADR 0030 and ADR 0032 are accepted, so no identity task waits for a decision. Each waits only for the earlier tasks it names.

Held checks are counted only after the peer has proven it holds the certificate key (FR-001-21). T001-045 takes that proof as a precondition from its caller. Producing it is the work of T001-050 (FR-001-24), so held checks are not wired to a connection before it.

## Data model

See [data-model.md](data-model.md). This change adds **TrustHolds** (held trust checks), which FR-001-19 to FR-001-22 need in both stacks.

## Contracts

- [contracts/identity-payload.md](contracts/identity-payload.md): the design of ADR 0030.
- [contracts/weak-key-warning.md](contracts/weak-key-warning.md)
- [contracts/node-trust-ports.ts](contracts/node-trust-ports.ts): TypeScript signatures for the unblocked Node parts. **[ASSUMPTION]** until built.

No wire change comes from the Node parity tasks. ADR 0030 adds `HopMessage.identity` and `E2eMessage.identity` to the `.proto` file. The weak key fields on a pending item are the wire change in T001-034.

## Research and decisions

| Topic | Decision | Why | Alternatives |
|---|---|---|---|
| Noise library (C#) | **Settled** ([ADR 0015](../../docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md)): vendor and retarget `Noise.NET` (Metalnem/noise) to `net10.0` in-repo at `src/dotnet/vendor/Noise/`, as a `ProjectReference`, not a NuGet package | Upstream NuGet is unmaintained since 2018-05-30 (revision 33); `Torann` and `HeroCrypt` had no confirmed track record. The retarget needed one real fix (an `unchecked` cast in a test) and passes upstream's own cacophony/multipsk/fallback vectors unmodified — verified 2026-11-25, not assumed | `Torann`, `HeroCrypt` (both unproven, not ruled out for a future ADR), hand-written primitives (forbidden), libsodium bindings directly (this fork already calls libsodium) |
| Signatures (C#) | `NSec.Cryptography` (Ed25519); `System.Security.Cryptography` for ECDSA/RSA chains | Maintained, constant-time | BouncyCastle |
| Noise and Ed25519 (Node) | **Settled** ([ADR 0016](../../docs/adr/0016-vendor-noise-xx-for-node-over-noble.md)): vendor a hand-written `XX`-only state machine at `src/node/vendor/noise/` (`@mcpbridge/vendor-noise`), over `@noble/curves`/`@noble/ciphers`/`@noble/hashes` | Neither npm candidate was usable: `noise-handshake` v4.2.1 hardcodes BLAKE2b, not SHA256 (cannot interop at all). `@chainsafe/libp2p-noise` v17.0.0 has the exact right cipher suite internally but its raw XX primitives aren't in its public `exports`. `node:crypto` has all three primitives but forces X25519 keys through a fixed-offset ASN.1 envelope instead of raw bytes. Verified 2026-11-26: official cacophony vector byte-exact, CVE-pattern regression tests ported from the C# fork, round-trip test — 16 tests passing. The own state machine is a temporary exception until a suitable library exists | `noise-handshake`, `@chainsafe/libp2p-noise` internals via unexported path (unsupported), `node:crypto` (ASN.1 ceremony, not ruled out for other uses), hand-written primitives (forbidden) |
| Certificate parsing (Node) | `node:crypto` `X509Certificate` | Built in, no native add-on | `@peculiar/x509` |
| Chain validation, CRL and OCSP (Node) | **Open.** T001-040 decides on Node 22 and records the choice here and in the compliance register | **[ASSUMPTION]** from knowledge, not tested: `node:crypto` checks one issuer link and signature, but offers no full path validation, CRL or OCSP | A maintained library (licence checked first); the operating system's tools. Hand-written ASN.1 or revocation checks are not proposed |
| Strict Ed25519 verification (Node) | **Settled** (ADR 0030): strict in both stacks, which for `@noble/curves` means not its default settings. [ADR 0033](../../docs/adr/0033-ed25519-verification-without-the-cofactor.md): the equation without the cofactor. `node:crypto` plus our own refusal of the 14 low-order encodings, for the key and for `R`, matched NSec in all 2,600 cases compared. `node:crypto` alone does not on Node 22.23.5. `@noble/curves` uses the cofactor, so it does not verify identity signatures | The `@noble/curves` default accepts a signature made with no private key under a low-order key (compliance register). The analysis tried this on Node 26, not Node 22 | `zip215: false`; `node:crypto` |
| API key pair generation (Node) | The issuer generates the pair and returns the private key once, as in C#. The library follows T001-040 and FR-001-25 | FR-001-09 | Accepting a public key from the caller, which would need enrolment checks not yet decided |
| Held checks (Node) | One in-memory aggregate whose hold-and-count step is synchronous | A held check lasts at most 60 s and belongs to one open connection. With no `await` between the count and the insert, two checks cannot both take the last place in one thread. A bridge in a worker thread keeps its own instance | A stored table; a lock |

## Risks

- A library change updates this plan and `Directory.Packages.props` / `package.json` together.
- The C# Noise library is now settled as a vendored fork (ADR 0015), not an open spike item; the remaining risk is upstream drift — re-evaluate if Metalnem/noise, `Torann` or `HeroCrypt` matures enough to drop the fork.
- The Node handshake state machine is the project's own code with no external review yet (T001-024). It is temporary: check at each release for a suitable maintained library (ADR 0016, "When this ends").
- The Node handshake object returns its hash at any step, although its comment says the value is valid only after message three. It also accepts a fixed ephemeral key, meant for test vectors only. The wrapper (T001-047) must expose neither, and must discard a handshake after any error.
- If no suitable revocation library exists for Node 22, FR-001-08 cannot be met in Node. That is reported to the owner, never skipped.
- Node parity is M2 work. The blocked part can move only after the same decisions that block M1.
