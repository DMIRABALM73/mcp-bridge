# Security notice: Node Noise implementation

**Audience:** stakeholders and collaborators who want to know whether this project's cryptographic
handshake can be trusted on the Node side, without reading the source. For the implementation
detail, see [ADR 0016](../adr/0016-vendor-noise-xx-for-node-over-noble.md) and
[src/node/vendor/README.md](../../src/node/vendor/README.md).

## What this is

The Node side of this project speaks the exact same published cipher suite as the C# side —
**`Noise_XX_25519_ChaChaPoly_SHA256`**, from the [Noise Protocol
Framework](https://noiseprotocol.org/) — so a Node connector and a C# bridge authenticate and
encrypt identically. See [the C# notice](noise-dotnet.md) for what that cipher suite is and why it
was chosen.

## Where it comes from, and why

Unlike the C# side, no existing Node package implemented this correctly: one candidate used the
wrong hash function internally (unable to produce a compatible result at all), and another had the
right cryptography but didn't make the pieces this project needs available to application code.
Research and the reasoning for ruling each one out is recorded in
[ADR 0016](../adr/0016-vendor-noise-xx-for-node-over-noble.md).

Rather than depend on either, this project's own small implementation lives at
`src/node/vendor/noise/`. It performs no cryptography itself: every actual operation (key
exchange, encryption, hashing) is delegated to [`@noble/curves`, `@noble/ciphers` and
`@noble/hashes`](https://paulmillr.com/noble/) — MIT-licensed libraries that have each been through
an independent third-party security audit (Cure53, 2022 and 2024). This project's own code is
limited to following the published Noise specification's own small set of steps for combining
those operations in the right order — the same approach the C# side takes with libsodium.

This is a temporary arrangement, approved by the project owner on 2026-11-26. It lasts until a
suitable maintained library appears; each release includes a check for one. The conditions are in
[ADR 0016](../adr/0016-vendor-noise-xx-for-node-over-noble.md).

## What we verified, and how

1. **Correctness against the published specification.** The implementation passes the Noise
   Protocol Framework's official test vector for this exact cipher suite — the same reference data
   used to check implementations in every other language, including the C# side of this project.
   A pass means byte-identical output to the reference.
2. **Resistance to the same two vulnerability classes checked on the C# side** — a
   session-desynchronization denial-of-service and an out-of-bounds-style missing-length-check
   pattern, both historically real CVEs in other languages' Noise libraries. See [the compliance
   register](crypto-compliance-register.md) for the CVE ids and the exact tests that prove each
   one.
3. **General correctness beyond the one official vector**, since only one covers this project's
   exact cipher suite: a round-trip test across a range of message sizes (from empty to the
   maximum allowed) and a key-rotation test.

## What this does *not* cover yet

- No external, paid cryptographic audit of this project's own small amount of code has been done
  (the underlying `@noble` libraries have been audited independently, as noted above, but the
  short amount of code combining them is this project's own and has not had a separate audit).
- The exact `@noble` library versions this project uses are newer than the versions covered by
  their most recent public audit — not a known problem, just not independently reviewed yet at
  this exact version. Tracked in [the compliance register](crypto-compliance-register.md).
- Signing of node identity (Ed25519, for certificates and API keys) is not yet built on the Node
  side either. This notice covers the handshake only.
- "Verified" here means checked against known, published vulnerability classes and the protocol's
  own reference data — it is not a claim that no vulnerability exists.

## Where to check this is still current

- [docs/security/crypto-compliance-register.md](crypto-compliance-register.md) — the live tracking
  table, with severities and status.
- `src/node/vendor/noise/test/` — the actual tests, runnable by anyone with the repository
  (`pnpm --dir src/node/vendor/noise test`).
- [ADR 0016](../adr/0016-vendor-noise-xx-for-node-over-noble.md) — the full decision record.
