# Vendored third-party source

Most code here is not ours: it is a third-party library whose upstream has no actively maintained
release for our target framework, copied and patched here rather than consumed as a NuGet
package. This folder keeps the upstream license, and every source file starts with a comment that
states its origin, whether it was changed and why. Project files do the same.
Every difference from upstream stays traceable to the original, so re-merging stays possible if the project revives (Constitution XII and XIII, [ADR 0019](../../../docs/adr/0019-modernization-is-allowed-when-traceable.md)).

Changed from upstream (commit `ec4a88d`):

| Files | Change |
|---|---|
| Almost every source file | Modernized to C# 14 and the .NET naming guidelines, including renamed public interfaces and named handshake results. **Why, where, how and the original code: [MODERNIZATION.md](MODERNIZATION.md).** Each changed file points to it |
| `Noise/CipherState.cs` | Fix: `Rekey()` takes the correct bytes and checks that a key is set |
| `Noise/Exceptions.cs`, `Noise/Curve25519.cs`, `Noise/Sha256.cs`, `Noise/Sha512.cs`, `Noise/Blake2b.cs`, `Noise.Tests/FixedKeyDh.cs` | Hardening: a failed `libsodium` call throws instead of being ignored. A low-order X25519 public key stops the handshake |
| `Noise/CipherState.cs` | Hardening: `SetNonce` is kept, but outdated in the current version and not to be used. A call does not compile ([MODERNIZATION.md](MODERNIZATION.md), HD-01) |
| `Noise.Tests/UtilitiesTest.cs` | Two test values are wrapped in `unchecked(...)` |
| Both project files | See the comment in each |

This project added `Noise.Tests/SecurityHardeningTest.cs`, `Noise/HandshakeWriteResult.cs`, `Noise/HandshakeReadResult.cs`, `MODERNIZATION.md`, and `.editorconfig` in this folder, which keeps the upstream tabs and makes an ignored `libsodium` return code (CA1806) a build error. The upstream examples project was not copied.

| Folder | Upstream | Why vendored |
|---|---|---|
| `Noise/`, `Noise.Tests/` | [Metalnem/noise](https://github.com/Metalnem/noise) (MIT, `LICENSE`) | Outdated: last package release 2018-05-30, last commit 2018-09-18, targets `netstandard1.3` / spec revision 33. Retargeted to `net10.0` here; `Noise.Tests` carries upstream's own cacophony/multipsk/fallback vectors, which all still pass. See [specs/001-trust-handshake/plan.md](../../../specs/001-trust-handshake/plan.md) and [ADR 0015](../../../docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md). |

## License note

Vendoring here does not change this project's own license terms. MIT (this fork, `NSec.Cryptography`) and ISC (`libsodium` itself) are both permissive, non-copyleft licenses: using or vendoring them only requires keeping the copyright/license notice (done, see `LICENSE` above), never relicensing the consuming project. None of the crypto dependencies here or under consideration (MIT, ISC, or Apache-2.0/MIT for `@chainsafe/libp2p-noise`, evaluated and not used — see `specs/001-trust-handshake/spec.md`) are GPL/LGPL/AGPL, so no copyleft obligation applies. The rest of this repository is Apache-2.0; the copied code stays MIT. Test data origins are in [Noise.Tests/Vectors/README.md](Noise.Tests/Vectors/README.md).
