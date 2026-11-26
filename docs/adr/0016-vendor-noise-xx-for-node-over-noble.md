# ADR 0016: Vendor a Noise_XX_25519_ChaChaPoly_SHA256 state machine for Node, over @noble

Status: Accepted · Date: 2026-11-26 · Source: David, 2026-11-26

## Decision

The Node Noise implementation is a vendored, hand-written `XX`-only state machine at `src/node/vendor/noise/` (package `@mcpbridge/vendor-noise`), built on `@noble/curves` (X25519), `@noble/ciphers` (ChaCha20-Poly1305) and `@noble/hashes` (SHA-256, HKDF) — all MIT-licensed, pure JS, no native add-on. Neither existing npm candidate from `specs/001-trust-handshake`'s Node research was usable, verified by installing both and reading their actual source, not just documentation:

- `noise-handshake` v4.2.1: correct `XX` message pattern, but its hash/KDF is hardcoded to BLAKE2b (`hkdf.js`, `HASHLEN = 64`) — no SHA-256 option exists anywhere in the module. It cannot produce `Noise_XX_25519_ChaChaPoly_SHA256`'s handshake hash under any configuration. Disqualified on protocol grounds.
- `@chainsafe/libp2p-noise` v17.0.0: internally hardcodes exactly `Noise_XX_25519_ChaChaPoly_SHA256` (`performHandshake.js`) with SHA-256 from `@noble/hashes` or `node:crypto` — an exact cipher-suite match. But the raw `XXHandshakeState`/`SymmetricState` primitives this project needs (to embed its own `IdentityPayload` in messages 2/3 and read out the handshake hash) live in `dist/src/protocol.js`, which is not listed in the package's `exports` map — Node refuses to import it from application code. The only public API is the full libp2p `ConnectionEncrypter`, shaped around libp2p's own `PeerId`/`MessageStream` model. Disqualified on API-surface grounds.

`node:crypto` was also considered as the primitive source instead of `@noble/*` (it has X25519, ChaCha20-Poly1305 and SHA-256 built in, confirmed by running them, not assumed). It was not chosen because X25519 keys only export/import through a fixed-offset ASN.1 envelope (44-byte SPKI, 48-byte PKCS8) — `@noble/curves` operates on raw 32-byte keys directly, matching how the Noise spec itself defines the DH function, with no envelope ceremony to strip. `@noble/curves` was also already the planned DH library before `noise-handshake` was ruled out (`src/node/CLAUDE.md`'s original "noise-handshake + @noble/curves" plan).

This mirrors the C# path (ADR 0015): a small state machine (`CipherState`, `SymmetricState`, `HandshakeState`, `Transport`, ~410 lines across 5 files) orchestrating maintained primitive libraries, not hand-written cryptography (Constitution XI). Unlike the C# fork, which retargets an existing reference implementation, this one is written fresh — scoped to `XX` only (Constitution XI: no speculative support for `IK`/`NK`/`NN`/psk patterns this project never runs) — and validated against:

- The official cacophony known-answer vector for this exact suite (`test/vectors/xx-25519-chachapoly-sha256.json`, extracted from the same `cacophony.txt` vendored for the C# fork): byte-exact ciphertext and handshake hash.
- The same CVE-pattern regression tests ported from `SecurityHardeningTest.cs` (flynn/noise CVE-2021-4239, noise-java CVE-2020-25021/22/23): failed decryption does not advance the nonce; oversized/undersized messages are rejected with real throws, not asserts.
- A round-trip test across payload sizes (0 to 65 519 bytes) and a rekey.

## Protocol rule change, approved by the owner

The protocol previously required that the Noise handshake come from a maintained library and never be hand-written. This decision needs a narrower rule: the primitives MUST come from maintained libraries, and the state machine that orchestrates them MAY be the project's own, provided both stacks pass the shared test vectors. David approved the change and this hand-written state machine on 2026-11-26, as a temporary relaxation: it lasts until a suitable library appears. The external cryptographic review required before 1.0 still applies and has not happened.

### When this ends

A library is suitable when it meets all of these:

- It is actively maintained.
- It runs exactly `Noise_XX_25519_ChaChaPoly_SHA256`.
- Its public API lets this project set the handshake payloads and read the handshake hash.
- It has a permissive license (Constitution XIII).
- It passes the shared test vectors and the security-hardening tests.

Check for one at each release, together with the re-check in `docs/security/threat-model.md`. When one qualifies, a new ADR that supersedes this one adopts it, and the vendored package is removed.

## A bug found while porting

Writing `Transport.rekey()` against the Noise spec's REKEY definition (first 32 bytes of `ENCRYPT(k, maxnonce, '', zeros)`) surfaced a real bug in the vendored C# fork: `CipherState.cs`'s `Rekey()` took bytes `[32..48)` of that output (the 16-byte Poly1305 tag) instead of `[0..32)` (the actual ciphertext), silently leaving half of every "new" key identical to the key it was replacing. Fixed in the same change; see [ADR 0015](0015-vendor-and-retarget-noise-net-to-net10.md)'s Security audit section for the detail and the regression test.

## Consequences

- `src/node/pnpm-workspace.yaml` adds `vendor/*` to its package globs alongside `packages/*`.
- `@mcpbridge/vendor-noise` depends on `@noble/curves`, `@noble/ciphers`, `@noble/hashes` (all MIT); no other package in the workspace takes a direct Noise dependency — they go through this one.
- The spike item in `specs/001-trust-handshake/spec.md` ("Noise library for Node") is settled; `plan.md`'s Research table and `tasks.md`'s T001-002 are updated to match.
- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
