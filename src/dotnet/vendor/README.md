# Vendored third-party source

Code here is not ours: it is a third-party library whose upstream has no actively-maintained
release for our target framework, vendored and patched in place rather than consumed as a NuGet
package. Each subfolder keeps the upstream license and states its provenance in its own `.csproj`.
Keep diffs from upstream small, so re-merging stays possible if the project revives.

| Folder | Upstream | Why vendored |
|---|---|---|
| `Noise/`, `Noise.Tests/` | [Metalnem/noise](https://github.com/Metalnem/noise) (MIT, `LICENSE`) | Unmaintained since 2018-05-30, targets `netstandard1.3` / spec revision 33. Retargeted to `net10.0` here; `Noise.Tests` carries upstream's own cacophony/multipsk/fallback vectors, which all still pass. See [specs/001-trust-handshake/plan.md](../../../specs/001-trust-handshake/plan.md) and [ADR 0015](../../../docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md). |

## License note

Vendoring here does not change this project's own license terms. MIT (this fork, `NSec.Cryptography`) and ISC (`libsodium` itself) are both permissive, non-copyleft licenses: using or vendoring them only requires keeping the copyright/license notice (done, see `LICENSE` above), never relicensing the consuming project. None of the crypto dependencies here or under consideration (MIT, ISC, or Apache-2.0/MIT for `@chainsafe/libp2p-noise`, evaluated and not used — see `specs/001-trust-handshake/spec.md`) are GPL/LGPL/AGPL, so no copyleft obligation applies. This repository itself has no root `LICENSE` file yet, which is a separate, unrelated decision for the project owner, not a consequence of vendoring.
