# ADR 0015: Vendor and retarget Noise.NET to net10.0

Status: Accepted · Date: 2026-11-25 · Source: David, 2026-11-25 · Its "keep the difference from upstream small" reason is superseded by [ADR 0019](0019-modernization-is-allowed-when-traceable.md) · Its statements on rekeying by renegotiation and on rekeying protecting the nonce limit are withdrawn by [ADR 0021](0021-rekey-with-noise-rekey.md)

## Decision

The C# Noise implementation is a vendored, in-repo fork of [Metalnem/noise](https://github.com/Metalnem/noise) (MIT), at `src/dotnet/vendor/Noise/`, referenced by `McpBridge.Infrastructure` as a `ProjectReference`, not a NuGet package. The upstream `Noise.NET` NuGet package (last published 2018-05-30, `netstandard1.3`, spec revision 33) is not used.

Research for `specs/001-trust-handshake` (2026-11-25) found no actively-maintained C# Noise Protocol Framework library: `Noise.NET` is abandoned, and the two newer candidates found (`Torann`, `HeroCrypt`) had no confirmed maintenance track record. Rather than depend on an abandoned package or an unproven one, the upstream source itself — a small, focused implementation that calls `libsodium` for primitives rather than hand-writing crypto — was forked and retargeted in place:

- `TargetFramework` moved from `netstandard1.3` to `net10.0`; the `System.Buffers`/`System.Memory`/`System.ValueTuple` compatibility packages were dropped (built into the BCL now); `libsodium` was bumped from 1.0.16 to 1.0.20.
- One real break on retarget: two `IntPtr` literal conversions in the test suite needed an explicit `unchecked` (newer Roslyn rejects the implicit wraparound). No production-code changes were needed for the retarget itself; two production fixes came later, from the 2026-11-26 audit (`Rekey()` byte range, and its missing real guard), recorded below.
- Upstream's own test suite — including the official cacophony, multipsk and fallback vectors — passes unmodified against the retarget.

## Security audit (2026-11-26)

Vendoring means we own this code's security posture, not just its build. Checked against the two named CVE classes that have hit other Noise implementations (cross-referenced against a third-party Noise Protocol Framework SWOT/CVE brief), with new regression tests in `src/dotnet/vendor/Noise.Tests/SecurityHardeningTest.cs`:

- **`CVE-2021-4239` (flynn/noise, Go) — two flaws: no halt at the 2^64 nonce limit, and the nonce advances even when authentication fails (lets one malformed packet permanently desync a session).** Neither is present here. `CipherState<T>` throws `OverflowException` before any `Encrypt`/`Decrypt` once `n == UInt64.MaxValue` (`CipherState.cs`). On a failed decrypt, `ChaCha20Poly1305.Decrypt`/`Aes256Gcm.Decrypt` throw `CryptographicException` from inside the libsodium call, before `CipherState.DecryptWithAd`'s `++n` ever runs — so a tampered message cannot advance the receive nonce. `FailedDecryptionDoesNotAdvanceNonce` proves this empirically: a tampered ciphertext is rejected, and the original, untampered ciphertext at the same nonce position still decrypts correctly afterward (if the nonce had advanced, that second call would also fail).
- **`CVE-2020-25021`/`25022`/`25023` (noise-java) — missing bounds checks in `encryptWithAd`/`decryptWithAd`, causing out-of-bounds read/write.** The low-level primitives (`ChaCha20Poly1305`, `Aes256Gcm`) only guard their size invariants with `Debug.Assert`, which compiles out in Release — by itself this would match the CVE's shape. But the actual untrusted-input boundaries, `HandshakeState.ReadMessage` and `Transport.ReadMessage`, enforce the same checks with real, always-on `throw new ArgumentException(...)` before ever calling into the cipher layer: message too large, message shorter than the AEAD tag, output buffer too small for the plaintext. `ReadMessageRejectsInputShorterThanTheAeadTag`, `ReadMessageRejectsInputLargerThanMaxMessageLength` and `WriteMessageRejectsPayloadBufferTooSmall` confirm these throw rather than touching the cipher layer with unchecked lengths. This holds for every current caller; it is an invariant of the current call graph (always validate at `HandshakeState`/`Transport`, never call `CipherState` directly with externally-derived lengths), not an independent guarantee at the primitive layer — worth remembering if this code is ever refactored.
- **0-RTT replay (`IK`/`NK` patterns):** not applicable — ADR 0002 mandates `XX` only.
- **Nonce exhaustion in practice:** `rekey_after_messages` (1,048,576 / 2^20, see `003-transport-framing`'s limits table) forces a rekey far below the 2^64 boundary where the above CVEs would even become reachable.
- **No identity/revocation in Noise itself:** already mitigated at the application layer, not left as a gap — `IdentityPayload` + `TrustPolicy` + the revocation checker (FR-001-08) are exactly the allowlist/key-pinning layer a bare Noise handshake needs on top.

## Rekey() bug, found and fixed (2026-11-26)

Writing the Node port ([ADR 0016](0016-vendor-noise-xx-for-node-over-noble.md)) against the Noise spec's REKEY definition (first 32 bytes of `ENCRYPT(k, maxnonce, '', zeros)`) surfaced a real bug here: `CipherState.cs`'s `Rekey()` took `key.Slice(Aead.KeySize)` — bytes `[32..48)`, the 16-byte Poly1305 tag — instead of `key.Slice(0, Aead.KeySize)` — bytes `[0..32)`, the actual ciphertext the spec calls for. Every "new" key after a rekey silently kept 16 bytes identical to the key it was replacing. Fixed; a regression test (`RekeyProducesAWorkingAndDifferentKey`) proves rekey still round-trips and changes the ciphertext, though it can't observe the specific byte range on its own — `CipherState` keeps `k` private by design, so the offset correctness rests on the spec citation, not the test. Not reachable today: no current code path calls `Transport.Rekey*To*()` yet (we rekey by session renegotiation per `rekey_after_messages`, not this ratchet), so this was latent, not exploited.

## Ignored libsodium results (2026-11-30)

The upstream code ignored the return value of 13 `libsodium` calls: nine in hashing and four in Curve25519, one of them in a test helper. Each now throws `CryptographicException` through `Exceptions.ThrowIfFailure` (FR-001-13).

- **What changes in practice:** `libsodium` refuses an X25519 operation whose result would be all zeros, as with a low-order peer key, and leaves the output buffer unwritten. The handshake's buffer starts zeroed, so the upstream code carried on with an all-zero shared secret. It now fails. No test or known input makes the other 12 calls fail.
- **Specification:** Noise rev 34 section 4.1 allows an error, or an output that does not depend on the private key, so the upstream behaviour was permitted. Section 12.1 (25519) allows the error but discourages it. The error is chosen as defence in depth, and because the Node stack's `@noble/curves` already rejects these keys. The choice is an open question in spec 001 until confirmed.
- **Evidence:** `SecurityHardeningTest` rejects seven low-order encodings, in `Dh` and, for the all-zero key, at the handshake boundary, and accepts their neighbours and the base point. For the calls that cannot be made to fail, `src/dotnet/vendor/.editorconfig` makes an ignored result (CA1806) a build error. Removing any one of the 13 checks stopped the build when tried on a copy.

## Consequences

- `Directory.Packages.props` no longer lists `Noise.NET`; it lists `libsodium` (native primitives, native to the vendored fork) and `Newtonsoft.Json` (needed by the vendored test project) instead.
- `docs/protocol/mcpbridge-protocol-v0.3.md` names "`Noise.NET`" as the C# library and says it is vendored at `src/dotnet/vendor/Noise/` (the name of the upstream package; the copied project builds an assembly named `Noise` and is not packaged); it is not the abandoned NuGet package.
- Nullable reference types are disabled in the vendored projects (`<Nullable>disable</Nullable>`) to keep the diff from upstream small; this does not relax nullable elsewhere.
- Future upstream activity on Metalnem/noise, or a newly-matured alternative (`Torann`, `HeroCrypt`, or others), is a reason to revisit this ADR, not a reason to drop the fork unilaterally.
- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
