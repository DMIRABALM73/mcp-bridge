# Vendored third-party source

Code here is not ours: it is written against a third-party gap (no suitable npm package exists)
rather than against a library whose source we copied in. Each subfolder states its provenance,
why it's here, and its license in its own `package.json` description and the table below. Keep
diffs focused and the surface area small, per Constitution XIII.

| Folder | What it is | Why vendored |
|---|---|---|
| `noise/` (`@mcpbridge/vendor-noise`) | A hand-written `Noise_XX_25519_ChaChaPoly_SHA256` state machine (the `XX` pattern only — ADR 0002), built on `@noble/curves`, `@noble/ciphers` and `@noble/hashes` (all MIT) | Neither npm candidate researched for `specs/001-trust-handshake` was usable: `noise-handshake` hardcodes BLAKE2b, not SHA-256; `@chainsafe/libp2p-noise` has the right cipher suite internally but doesn't export the raw primitives this project needs. Validated against the official cacophony vector for this suite, CVE-pattern regression tests ported from the C# fork, and a round-trip test. See [specs/001-trust-handshake/plan.md](../../../specs/001-trust-handshake/plan.md) and [ADR 0016](../../../docs/adr/0016-vendor-noise-xx-for-node-over-noble.md). |

`noise/` is a temporary exception: it is replaced once a suitable maintained library exists ([ADR 0016](../../../docs/adr/0016-vendor-noise-xx-for-node-over-noble.md), "When this ends").

## License note

`@noble/curves`, `@noble/ciphers` and `@noble/hashes` are all MIT (Paul Miller) — permissive,
non-copyleft. Using them here only requires keeping their license terms, never relicensing this
project. See [src/dotnet/vendor/README.md](../../dotnet/vendor/README.md)'s License note for the
same point made about the C# side; nothing vendored in this repo, on either stack, is GPL/LGPL/AGPL.
