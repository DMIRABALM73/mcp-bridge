# Security notice: C# Noise implementation

**Audience:** stakeholders and collaborators who want to know whether this project's cryptographic
handshake can be trusted, without reading the source. For the implementation detail, see
[ADR 0015](../adr/0015-vendor-and-retarget-noise-net-to-net10.md) and
[src/dotnet/vendor/README.md](../../src/dotnet/vendor/README.md).

## What this is

Every hop and every end-to-end session in this project authenticates and encrypts using one fixed,
published cipher suite: **`Noise_XX_25519_ChaChaPoly_SHA256`** — part of the
[Noise Protocol Framework](https://noiseprotocol.org/), a widely used, formally analyzable
handshake design (also used by WireGuard and WhatsApp, among others). This is not a cipher we
invented: it's a published specification, and the C# implementation of it is a retargeted fork of
an existing open-source implementation, not code written from scratch for this project.

## Where it comes from, and why

The fork is [Metalnem/noise](https://github.com/Metalnem/noise) (MIT-licensed), vendored into this
repository at `src/dotnet/vendor/Noise/` because the upstream NuGet package has had no release
since 2018 and targets an old .NET version. We retargeted it to the current .NET runtime. The
code was then changed for three reasons: a real bug in key rotation, missing error checks on calls
into the cryptography library (both described below), and modernization to current C# and .NET
naming standards. The modernization renames parts of the code and rewrites how much of it is
written, without intending any change in what it does. Every such change is listed, with the
original it replaced, in [the modernization record](../../src/dotnet/vendor/MODERNIZATION.md). The
published test vectors matched byte for byte before and after. This is not a security audit.

It calls out to [libsodium](https://doc.libsodium.org/) (ISC-licensed, maintained since 2013, with
a near-clean 13-year CVE history) for every actual cryptographic primitive — key exchange,
encryption, hashing. This project writes none
of its own. The copied code does contain two pieces written by hand rather than taken from a
maintained library: the key derivation step (HKDF), and one hash (BLAKE2s) that this project's
handshake does not use. The first does not meet the project's own protocol rule and is open.

## What we verified, and how

1. **Correctness against the published specification.** The implementation passes the Noise
   Protocol Framework's own official cross-implementation test vectors ("cacophony" vectors) —
   the same vectors other Noise implementations in other languages are checked against. A passing
   result means this implementation produces byte-identical output to the reference.
2. **Resistance to two specific, real vulnerability classes that have hit other Noise
   implementations** in other languages (a Go library and a Java library, both with public CVEs):
   a session-desynchronization denial-of-service, and an out-of-bounds memory read/write from a
   missing length check. Both were checked with tests that prove the *fix* works, not just that
   the code compiles — see [the compliance register](crypto-compliance-register.md) for the exact
   CVE ids, severities and the test names that prove each one.
3. **A real bug we found and fixed ourselves.** While building the companion Node implementation,
   we found that this C# fork's key-rotation function (`Rekey()`) took the wrong 16 bytes of its
   output, which would have silently weakened any key rotation it performed. It was fixed the same
   day it was found, with a regression test. It was not reachable by any code in this project at
   the time (nothing calls key rotation yet), so no deployed system was ever exposed to it.
4. **Errors are no longer ignored.** The original code did not check whether 13 calls into the
   underlying cryptography library had succeeded. In one case that matters: if the other side sends a
   deliberately weak public key, the library refuses to compute a shared secret, and the original code
   carried on with a secret made entirely of zeros. The published specification permits this, so we
   rate it low severity, but the handshake now stops with an error, as the Node implementation
   already did. The specification allows that choice for these keys, although its section on this key
   type discourages it; the project owner has still to confirm it. Tests prove the weak-key case. The
   other checks cannot be triggered by a test, so the build is set to fail if a result is ignored.
5. **Dependency hygiene.** The native `libsodium` version this project pins was checked against
   currently known advisories and bumped from 1.0.20 to 1.0.22 after research surfaced a real,
   recent CVE in a function this project doesn't use but which affects the same library — upgraded
   anyway, as a precaution, with the full test suite re-run to confirm nothing broke.

## A feature that is kept but switched off for developers

The copied library has a function that sets the message counter by hand. Used wrongly, it could
reuse a one-time number and weaken the encryption. Nothing in this project uses it. It is outdated
in the current version and marked so that any new code calling it directly fails to build. It is
kept because the published specification still includes it, and a future design for resuming a
session may need it.

## What this does *not* cover yet

- **Open findings from the 2026-11-30 review**, rated low or medium: the hand-written pieces above;
  one unused hash that reserves less working memory than the library now asks for (nothing is
  overwritten with the current version); and temporary copies of key material that are not erased.
  They are tracked in [the compliance register](crypto-compliance-register.md).
- After the handshake code reports an error, that handshake must be thrown away. The copied code
  does not enforce this, so the project's own wrapper around it, not yet built, has to.
- No external, paid cryptographic audit has been performed. One is planned before a 1.0 release
  (tracked as `T001-024`).
- Signing of node identity (certificates and API keys) is a separate, not-yet-built piece of this
  project (`NSec.Cryptography`, Ed25519) — this notice covers the handshake itself, not identity
  proof. It will get its own entry in the compliance register once built.
- "Verified" here means checked against known, published vulnerability classes and the protocol's
  own test vectors — it is not a claim that no vulnerability exists. Treat it the way you would any
  other software security claim: as current best effort, not a guarantee.

## Where to check this is still current

- [docs/security/crypto-compliance-register.md](crypto-compliance-register.md) — the live tracking
  table, with severities and status.
- `src/dotnet/vendor/Noise.Tests/SecurityHardeningTest.cs` — the actual tests, runnable by anyone
  with the repository (`dotnet test McpBridge.DotNet.slnx`).
- [ADR 0015](../adr/0015-vendor-and-retarget-noise-net-to-net10.md) — the full decision record.
