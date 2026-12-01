# Cryptographic library compliance register

This tracks known CVE patterns and OWASP risk categories **per cryptographic library or
hand-written cipher component**, across both stacks — distinct from
[threat-model.md](threat-model.md), which tracks protocol- and architecture-level risks (replay,
downgrade, SSRF, and so on). Each row here names the actual library or vendored file the risk
applies to, a severity, current status, and the evidence for that status: a CVSS v3.1 severity
band where a real CVE anchors the row, our own judgement where none exists yet. Constitution
VII's rule applies throughout: a "Mitigated" status rests on a **paired** test (the invalid side
throws, the valid side next to it still succeeds), not a single one-sided check.

Severity bands (CVSS v3.1): **Critical** 9.0–10.0 · **High** 7.0–8.9 · **Medium** 4.0–6.9 · **Low** 0.1–3.9.

## C# stack

| Component | Risk | Severity | Status | Evidence |
|---|---|---|---|---|
| `src/dotnet/vendor/Noise/` (Metalnem/noise fork) | CVE-2021-4239 pattern (flynn/noise, Go): nonce advances on failed decrypt, no halt at 2^64 | High (7.7) | **Mitigated** | `SecurityHardeningTest.FailedDecryptionDoesNotAdvanceNonce`; nonce halt verified by reading `CipherState.cs` (not independently testable without 2^64 messages). [ADR 0015](../adr/0015-vendor-and-retarget-noise-net-to-net10.md) |
| `src/dotnet/vendor/Noise/` | CVE-2020-25021/22/23 pattern (noise-java): missing bounds checks in `encryptWithAd`/`decryptWithAd` → OOB read/write | Critical (9.8) | **Mitigated** | `ReadMessageRejects.../ReadMessageAccepts...` and `WriteMessage...` paired tests (9 total) at the real untrusted-input boundary (`HandshakeState`/`Transport`), not the `Debug.Assert`-only primitive layer. [ADR 0015](../adr/0015-vendor-and-retarget-noise-net-to-net10.md) |
| `src/dotnet/vendor/Noise/`'s own `Rekey()` | Project-specific: took the AEAD tag instead of the ciphertext bytes, leaving half the "new" key equal to the old one | Medium (no caller yet, but the protocol requires this path: ADR 0021) | **Open: evidence** | Fixed 2026-11-26; `RekeyProducesAWorkingAndDifferentKey`, `RekeyThrowsBeforeAKeyIsSet`. [ADR 0015](../adr/0015-vendor-and-retarget-noise-net-to-net10.md) 2026-11-30: the fix is in place, but no test can tell it from the bug, which Constitution XIII requires; known-answer test T001-031 |
| `src/dotnet/vendor/Noise/` calls into `libsodium` | Upstream ignored 13 return codes, so a refused low-order X25519 key left an all-zero shared secret in the handshake (OWASP A02) | Low (our judgement: Noise rev 34 section 4.1 permits it, and it is not a known CVE) | **Mitigated** | Fixed 2026-11-30 (FR-001-13). Paired tests: `DhRejectsALowOrderPublicKey`/`DhAcceptsAPublicKeyThatIsNotOfLowOrder`, `HandshakeFailsOnALowOrderEphemeralKey`/`HandshakeContinuesWithAnOrdinaryEphemeralKey`. The 12 calls with no known failing input rest on CA1806 as a build error, not on a test. [ADR 0015](../adr/0015-vendor-and-retarget-noise-net-to-net10.md) |
| `src/dotnet/vendor/Noise/Hkdf.cs` (hand-written HMAC and HKDF over `libsodium` SHA-256) | The protocol (Libraries) requires HKDF from a maintained library (OWASP A02) | Medium (our judgement: conformance) | **Open** | Found 2026-11-30. `System.Security.Cryptography.HKDF` gave identical output in 4,000 random cases. Decided 2026-11-30: use the .NET HKDF for the SHA-2 suites and keep BLAKE2 for compliance; not yet built |
| `src/dotnet/vendor/Noise/Blake2s.cs` (managed hash implementation, not in the project's suite) | Hand-written primitive shipped and selectable by protocol name | Low (our judgement) | **Open** | Found 2026-11-30 by reading the code. The upstream known-answer tests are in the vendored test project |
| `src/dotnet/vendor/Noise/Blake2b.cs` state allocation (not in the project's suite) | Sized for 361 bytes; `libsodium` 1.0.22 reports 384 | Low (our judgement: latent) | **Open** | Found 2026-11-30. A marker-pattern test showed 361 bytes written, so nothing is overwritten with this version |
| `src/dotnet/vendor/Noise/CipherState.cs` `SetNonce` | Setting the nonce directly can repeat it under one key, breaking ChaCha20-Poly1305 and AES-GCM protection (OWASP A02) | Low today (our judgement: nothing calls it); severe if misused | **Mitigated** | 2026-11-30 (FR-001-14): a direct call is a build error; `SettingTheNonceDirectlyIsABuildError`. Reflection is not stopped. [Record](../../src/dotnet/vendor/MODERNIZATION.md), HD-01 |
| `src/dotnet/vendor/Noise/` modernization (2026-11-30) | A rewrite of cryptographic code could change behaviour or remove a guard | Low (our judgement) | **Mitigated** | Published vectors and the 2 long BLAKE2 tests pass before and after; all 13 `libsodium` check removals still stop the build; `DllImport` kept because `LibraryImport` disabled that guard. [Record](../../src/dotnet/vendor/MODERNIZATION.md). Not an external review |
| `src/dotnet/vendor/Noise/` intermediate secrets | Stack copies of key material are not wiped | Low (our judgement) | **Open** | Found 2026-11-30 by reading the code |
| `libsodium` (NuGet, native primitives under the vendored fork) | CVE-2025-69277: insufficient validation in `crypto_core_ed25519_is_valid_point` | Medium (4.5, per vendor trackers) | **Mitigated** | Not reachable today regardless (our fork's P/Invoke surface, `Libsodium.cs`, calls no Ed25519 function — grep-verified) — and the pinned version was bumped 1.0.20 → **1.0.22** anyway (`Directory.Packages.props`, 2026-11-26) as hygiene, confirmed a drop-in with the full test suite green |
| `NSec.Cryptography` (planned, FR-001-08, T001-008 not yet implemented) | Same CVE-2025-69277 function, reachable once Ed25519 signature verification is implemented — NSec.Cryptography 26.4.0 gets its native library from the `libsodium` NuGet package above (declared range `[1.0.22, 1.0.23)`) | Medium (4.5) | **Pending** — not yet built | Dependency range read from the package's nuspec. When implementing T001-008: confirm the resolved `libsodium` version still includes the fix; re-check then, not from this entry |
| `System.Security.Cryptography` (planned, ECDSA P-256 / RSA 3072 for `IdentitySigner`/`IdentityVerifier`, T001-008) | OWASP A02: weak signature scheme choice (RSA PKCS#1 v1.5 vs PSS; curve choice) | — | **Pending** — not yet built | Rule to apply at implementation: RSA signatures MUST use PSS padding, never PKCS#1 v1.5; ECDSA MUST use P-256 or stronger, never P-192/P-224 |
| HMAC chain for audit-log integrity (FR-007, `prev_hash`) | Construction is specified (HMAC-SHA256 keyed from the OS secret store, signed daily checkpoint — protocol doc); implementation library not yet pinned | — | **Open** — not yet built | Expected to use the same stack primitives (`System.Security.Cryptography.HMACSHA256` / `@noble/hashes/hmac`); confirm at implementation time |

## Node stack

| Component | Risk | Severity | Status | Evidence |
|---|---|---|---|---|
| `src/node/vendor/noise/` (hand-written XX state machine) | CVE-2021-4239 pattern | High (7.7) | **Mitigated** | `security-hardening.test.ts`: "a failed decryption does not advance the receive nonce" |
| `src/node/vendor/noise/` | CVE-2020-25021/22/23 pattern | Critical (9.8) | **Mitigated** | Paired bounds-check tests (reject/accept at the AEAD-tag and `MAX_MESSAGE_LENGTH` boundaries) |
| `@noble/curves`, `@noble/ciphers`, `@noble/hashes` (primitives under the vendored state machine) | Supply-chain / implementation-bug risk in the primitive libraries themselves | — | **Monitoring** | Independently audited by Cure53: hashes at v1.0.0 (Jan 2022), ciphers/curves at v0.6.0/v1.5.0 (Sep 2024, funded by OpenSats). Our pinned versions (`^2.0.1`, resolving to 2.4.0 at install time) are **newer than the audited scope** — not a known issue, but not covered by those reports either; re-check before bumping further |
| `node:crypto` (`X509Certificate` parsing, per `specs/001-trust-handshake/plan.md`) | Node/OpenSSL CVEs | — | **Monitoring** | Covered by "patched runtimes only" in [threat-model.md](threat-model.md); no separate pin to track |
| Ed25519 signing (planned, Node side of T001-008/T001-021) | Library not yet chosen | — | **Open** `[ASSUMPTION]` | Likely `@noble/curves`'s `ed25519` export (already a dependency via `@mcpbridge/vendor-noise`); confirm at implementation time |

## Re-verification

- At each release, check whether a suitable maintained Noise library now exists for Node. The hand-written state machine is a temporary exception; [ADR 0016](../adr/0016-vendor-noise-xx-for-node-over-noble.md) lists the conditions that end it.
- Re-run this register's "Mitigated" rows whenever the underlying library version changes (`libsodium`, `@noble/*`, `NSec.Cryptography`) — a version bump can reintroduce a pattern a prior version didn't have, or fix one listed here as a historical reference.
- `docs/security/threat-model.md`'s own "Re-check each release" section (`pnpm audit`, `dotnet list package --vulnerable`) is the first alarm for a new CVE against a pinned package; this register is where the result gets triaged into a severity and a status, not just a yes/no.
- CVE ids and CVSS scores above were current as of 2026-11-26 research; verify against the current NVD/GitHub Security Advisories entry before relying on a severity band in an incident.
