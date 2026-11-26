# Vendored third-party source

Most code here is not ours: it is a third-party library whose upstream has no actively maintained
release for our target framework, copied and patched here rather than consumed as a NuGet
package. This folder keeps the upstream license, and every source file starts with a comment that
states its origin, whether it was changed and why. Project files do the same.
Keep diffs from upstream small, so re-merging stays possible if the project revives.

Changed from upstream (commit `ec4a88d`, compared 2026-11-26): `Noise/CipherState.cs`, `Noise.Tests/UtilitiesTest.cs` and both project files. `Noise.Tests/SecurityHardeningTest.cs` was added by this project. All other source files are unchanged apart from the origin comment. The upstream examples project was not copied.

| Folder | Upstream | Why vendored |
|---|---|---|
| `Noise/`, `Noise.Tests/` | [Metalnem/noise](https://github.com/Metalnem/noise) (MIT, `LICENSE`) | Outdated: last package release 2018-05-30, last commit 2018-09-18, targets `netstandard1.3` / spec revision 33. Retargeted to `net10.0` here; `Noise.Tests` carries upstream's own cacophony/multipsk/fallback vectors, which all still pass. See [specs/001-trust-handshake/plan.md](../../../specs/001-trust-handshake/plan.md) and [ADR 0015](../../../docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md). |

## License note

Vendoring here does not change this project's own license terms. MIT (this fork, `NSec.Cryptography`) and ISC (`libsodium` itself) are both permissive, non-copyleft licenses: using or vendoring them only requires keeping the copyright/license notice (done, see `LICENSE` above), never relicensing the consuming project. None of the crypto dependencies here or under consideration (MIT, ISC, or Apache-2.0/MIT for `@chainsafe/libp2p-noise`, evaluated and not used — see `specs/001-trust-handshake/spec.md`) are GPL/LGPL/AGPL, so no copyleft obligation applies. The rest of this repository is Apache-2.0; the copied code stays MIT. Test data origins are in [Noise.Tests/Vectors/README.md](Noise.Tests/Vectors/README.md).
