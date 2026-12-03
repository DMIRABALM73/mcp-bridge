# WORK IN PROGRESS
# MCP Cross-Connect Bridge

A protocol and reference implementation that cross-connects MCP endpoints in both directions when clients sit behind NAT on dynamic IPv4/IPv6 addresses. Typical use: a website or agent on the internet calling a privately hosted LLM engine at home (native or OpenAI-compatible API), over an end-to-end encrypted channel the relay cannot read.

Status: **spec v0.3, skeleton code**. Specs and plans are complete for M1-M4; domain rules are implemented with tests in both stacks; the Noise handshake primitives are vendored and tested in both stacks (ADR 0015, ADR 0016); transport, identity signing and hosts are stubs that point at their tasks.

Project stage: **before MVP** (checked 2026-12-01; [Constitution XV](.specify/memory/constitution.md)). No path works end to end yet. Any change, a breaking one included, is allowed when it is properly supported and justified. Once the owner records that the MVP is reached, every change needs a bug report or a feature improvement request.

## Start here

| You want to | Open |
|---|---|
| **See vendored dependencies (seminal, not optional reading)** | [src/dotnet/vendor/README.md](src/dotnet/vendor/README.md), [src/node/vendor/README.md](src/node/vendor/README.md) — what's forked in, from where, under what license, and why (Constitution XIII) |
| **Check crypto trust and compliance (stakeholders and collaborators)** | [docs/security/README.md](docs/security/README.md) — per-build security notices and the CVE/OWASP compliance register |
| Know what `blake2-kat.json` is, and why secret scanners flag it | [docs/security/blake2-kat-test-data.md](docs/security/blake2-kat-test-data.md): public BLAKE2 known-answer test data, not secrets |
| Understand the protocol | [docs/protocol/mcpbridge-protocol-v0.3.md](docs/protocol/mcpbridge-protocol-v0.3.md) |
| Understand the Ed25519 cofactor check, in plain language | [docs/security/ed25519-cofactor-explained.md](docs/security/ed25519-cofactor-explained.md) — what it is, the values 0 and 3, and why the project uses 0 ([ADR 0033](docs/adr/0033-ed25519-verification-without-the-cofactor.md)) |
| See the architecture | [docs/architecture/overview.md](docs/architecture/overview.md), [context map](docs/architecture/context-map.md), [layering](docs/architecture/layering.md) |
| Pick up work | [specs/README.md](specs/README.md) (10 features, milestones M1-M4) |
| Know what is settled | [docs/adr/README.md](docs/adr/README.md) |
| The real deployment | [docs/reference/host-llm-engine-client.md](docs/reference/host-llm-engine-client.md) |
| Agent rules | [CLAUDE.md](CLAUDE.md) (Claude Code) and [.github/copilot-instructions.md](.github/copilot-instructions.md) (Copilot), kept identical |

## Repository layout

```
.claude/                 Claude Code: commands (spec-kit workflow), agents (3 review roles), settings
.github/                 Copilot mirror: copilot-instructions, prompts, agents, instructions; CI; PR template
.specify/                Spec-kit memory (constitution) and templates, shared by both agents
specs/NNN-feature/       spec.md, plan.md, tasks.md, data-model.md, contracts/, checklists/
docs/                    protocol (normative), architecture, ADRs, security, reference deployment
proto/mcpbridge/v1/      the wire contract (proto3), buf config
testvectors/             byte-level vectors both stacks must pass
plugins/engines/         engine plugin specs (JSON), one per compatible client, and their schema (ADR 0018)
plugins/mcp/             the MCP profile (JSON): revision, minimum features, limits and what is verified (ADR 0029)
tests/e2e/               Playwright: the local connector's UI, one folder per app (C#, Node)
src/dotnet/              C# (.NET 10 and .NET 11): SharedKernel, Domain, Application, Infrastructure, Protocol, hosts
src/dotnet/vendor/       Vendored third-party source (last resort only); see vendor/README.md and Constitution XIII
tests/dotnet/            Domain, Application, Infrastructure, Architecture, Interop tests
src/node/                TypeScript (Node 22) pnpm workspace: protocol, core, emcpc, bridge, lmcpc, lc-llm-engine
src/node/vendor/         Vendored third-party source (last resort only); see vendor/README.md and Constitution XIII
scripts/                 new-feature (sh/ps1), agent mirror check
McpBridge.slnx           Visual Studio 2026 solution (C# + Node .esproj)
McpBridge.DotNet.slnx    C# only (CI, machines without Node)
mcp-bridge.code-workspace  VS Code multi-root workspace
```

## Code structure: DDD contexts, layered-feature folders

Five bounded contexts (`Trust`, `Channel`, `Messaging`, `Endpoints`, `Operations`) over a small `SharedKernel`. Layers point inward (`Domain` <- `Application` <- `Infrastructure` <- `Hosts`), and inside each layer folders go `<Context>/<Feature>/`:

```
src/dotnet/McpBridge.Domain/Trust/IpApprovals/IpPrefix.cs
src/dotnet/McpBridge.Application/Trust/IpApprovals/ApprovePrefix/ApprovePrefixHandler.cs
tests/dotnet/McpBridge.Domain.Tests/Trust/IpApprovals/IpPrefixTests.cs
src/node/packages/core/src/domain/trust/ip-approvals/ip-prefix.ts
src/node/packages/core/src/application/trust/ip-approvals/approve-prefix/approve-prefix.ts
```

Architecture tests enforce this in both stacks (`McpBridge.Architecture.Tests`, `core/test/architecture.test.ts`).

## Vendoring

A dependency is vendored (its source copied into or written fresh inside this repo, not pulled from a package registry) only as a last resort, when no actively-maintained or API-suitable alternative exists for the target framework — never by default. Each case needs: an ADR recording what was ruled out and why (ADR 0015 for C#, ADR 0016 for Node), a permissive license kept verbatim next to the code (MIT/ISC/BSD/Apache-2.0/public domain only — a copyleft license such as GPL/LGPL/AGPL needs the project owner's explicit sign-off before it can be vendored, since it can force the rest of the codebase under the same terms), an entry in that stack's `vendor/README.md`, and, if the code is security-critical, a regression test against known CVE patterns in sibling implementations, not just a code read. Full rule: Constitution Principle XIII (`.specify/memory/constitution.md`). Current instances: `src/dotnet/vendor/Noise/` ([src/dotnet/vendor/README.md](src/dotnet/vendor/README.md)) and `src/node/vendor/noise/` ([src/node/vendor/README.md](src/node/vendor/README.md)).

## Prerequisites

- .NET SDK 10 (global.json rolls forward to newer SDKs)
- Node 22.12+ and pnpm 10 (`corepack enable`)
- Optional: `buf` (installed by `pnpm install` as a dev dependency) for proto lint and TypeScript codegen

## Build and test

```bash
# Node (also needed before building McpBridge.slnx in Visual Studio)
cd src/node && pnpm install && pnpm gen && pnpm -r build && pnpm -r test

# C#
dotnet build McpBridge.DotNet.slnx
dotnet test McpBridge.DotNet.slnx
```

**Visual Studio 2026:** open `McpBridge.slnx`. The `.vsconfig` file prompts for the ASP.NET, .NET desktop and Node.js workloads. The Node workspace appears as `McpBridge.Node.esproj`; its Vitest tests show in Test Explorer.

**VS Code:** open `mcp-bridge.code-workspace`, accept the recommended extensions (C# Dev Kit, Buf, Vitest, Claude Code, Copilot Chat). Tasks and launch configurations are in `.vscode/`.

## License

Licensed under [Apache-2.0](LICENSE); see [NOTICE](NOTICE). Dependencies keep their own licenses, listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). To report a vulnerability, follow [SECURITY.md](SECURITY.md).

Commercial use, changes and forks are welcome under Apache-2.0. Please keep a fair reference to where the work came from: when you redistribute it, pass on the license, keep the existing notices, include the attribution in [NOTICE](NOTICE) and mark the files you changed.

A switch to the MIT License is under consideration for when additional contributors join. Until then the project stays under Apache-2.0. A change would apply only to future versions. Contributors license their contributions under both Apache-2.0 and MIT, so that switch stays possible ([CONTRIBUTING.md](CONTRIBUTING.md)).

**AI-assisted work.** Parts of this repository (code, tests, specifications, plans, decision records and documentation) were drafted or written with AI tools. A human maintainer reviews and accepts every change, and all of it falls under the license terms above. Every contributor, whether or not they used AI tools, MUST comply with the licensing and disclosure rules in [CONTRIBUTING.md](CONTRIBUTING.md#ai-assisted-work).

To contribute, read [CONTRIBUTING.md](CONTRIBUTING.md) and the [Code of Conduct](CODE_OF_CONDUCT.md).

## Third-party contributions and acknowledgements

This project builds on work that other people published under open-source and free licences. That includes the libraries it uses directly, the further libraries those depend on, and the code and test data copied into this repository. We recognise those contributions with thanks. Each remains the property of its authors and is used under the terms of its own licence; this repository's Apache-2.0 licence does not replace them. [License scope](docs/licensing/license-scope.md) explains which licences apply, which kinds of dependency need approval, and what distributing the project requires.

- **Used as published:** third-party packages are not modified. [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) lists direct and indirect dependencies with the licences they declare.
- **Copied and changed, as an exception:** the .NET Noise library is a copy of [Metalnem/noise](https://github.com/Metalnem/noise) by Nemanja Mijailovic (MIT), because the original is outdated. Its changes are marked in the source ([details](src/dotnet/vendor/README.md)). It credits earlier BLAKE2 C# work by Dominik Reichl and Christian Winnerlein.
- **Written here to fill a gap:** the Node Noise handshake follows the Noise Protocol Framework specification and relies on the unmodified `@noble` libraries by Paul Miller (MIT) ([details](src/node/vendor/README.md)).
- **Test data:** from the BLAKE2, noise-c, cacophony and snow projects, received through Metalnem/noise ([details](src/dotnet/vendor/Noise.Tests/Vectors/README.md); [exactly what `blake2-kat.json` is](docs/security/blake2-kat-test-data.md)).

## Spec-driven workflow

Both agents run the same commands from the same specs:

`/speckit.specify` -> `/speckit.clarify` -> `/speckit.plan` -> `/speckit.tasks` -> `/speckit.analyze` -> `/speckit.implement`, plus `/review.three-roles` (Systems architect, CISO, Tech lead).

Claude Code reads `.claude/commands/` and `.claude/agents/`; Copilot reads `.github/prompts/` and `.github/agents/`. Their bodies are identical; `node scripts/check-agent-mirror.mjs` fails if they drift (part of CI, which is disabled for now, so run it yourself). Create a new feature folder with `scripts/new-feature.sh <name>` or `scripts/new-feature.ps1 -Name <name>`.

## Verified so far (2026-11-26)

- C#: `dotnet build McpBridge.DotNet.slnx` compiles with 0 errors; `dotnet test` passes 286 tests (2 upstream long-running Blake2 tests skipped), including the vendored Noise fork's cacophony vectors and security-hardening tests.
- Node: `pnpm -r build` clean; `pnpm -r test` passes 214 Vitest tests, including the vendored Noise package's cacophony vector and security-hardening tests.
- Agent mirror check: 16 pairs in sync.
