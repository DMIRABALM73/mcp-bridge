# MCP Cross-Connect Bridge

A protocol and reference implementation that cross-connects MCP endpoints in both directions when clients sit behind NAT on dynamic IPv4/IPv6 addresses. Typical use: a website or agent on the internet calling a local Ollama, Qwen, Hugging Face TGI/vLLM or OpenAI-compatible engine at home, over an end-to-end encrypted channel the relay cannot read.

Status: **spec v0.3, skeleton code**. Specs and plans are complete for M1-M4; domain rules are implemented with tests in both stacks; transport, crypto and hosts are stubs that point at their tasks.

## Start here

| You want to | Open |
|---|---|
| Understand the protocol | [docs/protocol/mcpbridge-protocol-v0.3.md](docs/protocol/mcpbridge-protocol-v0.3.md) |
| See the architecture | [docs/architecture/overview.md](docs/architecture/overview.md), [context map](docs/architecture/context-map.md), [layering](docs/architecture/layering.md) |
| Pick up work | [specs/README.md](specs/README.md) (9 features, milestones M1-M4) |
| Know what is settled | [docs/adr/README.md](docs/adr/README.md) |
| The real deployment | [docs/reference/hostinger-ollama.md](docs/reference/hostinger-ollama.md) |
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
tests/e2e/               Playwright: the local connector's UI, one folder per app (C#, Node)
src/dotnet/              C# (.NET 10): SharedKernel, Domain, Application, Infrastructure, Protocol, hosts
tests/dotnet/            Domain, Application, Infrastructure, Architecture, Interop tests
src/node/                TypeScript (Node 22) pnpm workspace: protocol, core, emcpc, bridge, lmcpc, lc-ollama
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

## Spec-driven workflow

Both agents run the same commands from the same specs:

`/speckit.specify` -> `/speckit.clarify` -> `/speckit.plan` -> `/speckit.tasks` -> `/speckit.analyze` -> `/speckit.implement`, plus `/review.three-roles` (Systems architect, CISO, Tech lead).

Claude Code reads `.claude/commands/` and `.claude/agents/`; Copilot reads `.github/prompts/` and `.github/agents/`. Their bodies are identical; `node scripts/check-agent-mirror.mjs` (run in CI) fails if they drift. Create a new feature folder with `scripts/new-feature.sh <name>` or `scripts/new-feature.ps1 -Name <name>`.

## Verified so far (2026-11-25)

- Node workspace: install, build, `buf lint`, TypeScript codegen from the proto, and 34 Vitest tests pass on Node 22.
- Agent mirror check: 16 pairs in sync.
- C#: every `.cs` file parses; **not yet compiled or run**, because no .NET SDK was available where this skeleton was generated. Run `dotnet build McpBridge.DotNet.slnx` first and fix anything it reports.
