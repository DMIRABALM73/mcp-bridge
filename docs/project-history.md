# Project status and history

**For:** contributors and readers who want to know how far the project is and how it got here.

## Current status

Checked 2026-12-03.

- **Specification v0.3, skeleton code.** Specifications and plans are complete for milestones M1 to M4.
- Domain rules are implemented with tests in both stacks, and the Noise handshake is vendored and tested in both stacks ([ADR 0015](adr/0015-vendor-and-retarget-noise-net-to-net10.md), [ADR 0016](adr/0016-vendor-noise-xx-for-node-over-noble.md)).
- Transport, identity signing and hosts are stubs that point to their tasks.
- **No path works end to end yet.**

## Project stage

**Before MVP** (checked 2026-12-01; [Constitution XV](../.specify/memory/constitution.md)).

- Any change, including a breaking one, is allowed when it is properly supported and justified: the reason written down, the specification changed first, tests, and a new ADR to reopen a settled decision.
- The MVP is the milestone M1 core path working end to end. **[ASSUMPTION]**, as marked in the constitution; still to be confirmed by the owner.
- Once the owner records that the MVP is reached, every change needs a bug report or a feature improvement request.

## History

| Date | What happened |
|---|---|
| 2026-11-25 | Initial specification v0.3, skeleton code and tests in both stacks |
| 2026-11-26 | Prepared for public use: Apache-2.0 license, notices and security policy. The Noise handshake vendored for .NET and Node. Engine plugins and the engine address rules ([ADR 0017](adr/0017-engine-addresses-loopback-or-private-network.md), [ADR 0018](adr/0018-engine-plugins-json-specs-and-factory.md)). Contribution guidelines and code of conduct |
| 2026-11-30 | The copied Noise library modernized to C# 14 and .NET naming; C# standards review |
| 2026-12-01 | Constitution 2.11.0 adds the project stage (Principle XV). Identity proven after the Noise handshake, TLS 1.3 on the bridge listener, .NET 11 alongside .NET 10 LTS. CI disabled by the owner's decision |
| 2026-12-02 | Decisions ADR 0019 to 0034 merged, including identity test vectors and Ed25519 verification |
| 2026-12-03 | The project moved to a new GitHub repository; pull request numbers start again from 1. Secret scan configuration and the BLAKE2 test data notice, rules for AI-assisted work, ignore rules for local files, and a README that shows how the bridge works |

Settled decisions are listed in [the ADR index](adr/README.md); the full record of changes is the Git history.
