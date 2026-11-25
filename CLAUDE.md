# MCP Cross-Connect Bridge: agent guide

This repository is developed **spec first**. Every change starts from a feature folder under `specs/`, and code follows the plan and tasks written there. The same rules apply to Claude Code (this file and `.claude/`) and GitHub Copilot (`.github/copilot-instructions.md`, `.github/prompts/`, `.github/agents/`, `.github/instructions/`). The two sets are mirrors: change both, and run `node scripts/check-agent-mirror.mjs` before committing.

## Sources of truth, in order

1. `.specify/memory/constitution.md`: principles that win over everything else.
2. `docs/protocol/mcpbridge-protocol-v0.3.md`: the normative protocol (RFC 2119 words).
3. `docs/adr/`: settled decisions. Do not reopen one without a new ADR that supersedes it.
4. `specs/NNN-feature/`: `spec.md` (what and why), `plan.md` (how, where in the code), `tasks.md` (ordered work).
5. `proto/mcpbridge/v1/mcpbridge.proto`: the wire contract. C# and TypeScript are generated from it.

## Spec workflow

| Step | Claude Code | GitHub Copilot | Output |
|---|---|---|---|
| Principles | `/speckit.constitution` | `/speckit.constitution` | `.specify/memory/constitution.md` |
| New feature | `/speckit.specify <description>` | same | `specs/NNN-name/spec.md` |
| Resolve unknowns | `/speckit.clarify` | same | Clarifications section in `spec.md` |
| Technical plan | `/speckit.plan` | same | `plan.md`, `data-model.md`, `contracts/` |
| Task list | `/speckit.tasks` | same | `tasks.md` |
| Consistency check | `/speckit.analyze` | same | Report, no edits |
| Build | `/speckit.implement [task ids]` | same | Code and tests, tasks ticked |
| Three-role review | `/review.three-roles` | same | Review notes in the feature folder |

## Architecture rules (short form; full text in `docs/architecture/`)

- **Bounded contexts (DDD):** `Trust`, `Channel`, `Messaging`, `Endpoints`, `Operations`, plus a small `SharedKernel`. A context never reaches into another context's internals; it uses the other context's application interface or a domain event.
- **Layers:** `Domain` <- `Application` <- `Infrastructure` <- `Hosts`. Domain has no dependencies beyond the SharedKernel. Application defines ports; Infrastructure implements them. Hosts only compose.
- **Layered-feature folders:** inside each layer, folders go `<Context>/<Feature>/`. A feature folder holds everything for that feature in that layer (command, handler, validator, DTOs, tests mirror the same path).
- **Two stacks, one wire:** C# (.NET 10) is the main implementation. TypeScript on Node 22 is used for the local receivers (LMCPC, LC) and Node-only hosts (EMCPC plus bridge role on managed hosting). Both must pass `testvectors/` before any interop claim.

## Security rules that are never relaxed

- Identity comes only from the Noise XX handshake (`Noise_XX_25519_ChaChaPoly_SHA256`) with the identity payload. TLS is plumbing.
- No bearer keys and no shared-secret API keys. Verifiers store public keys only.
- The bridge never decrypts, logs or rewrites payloads. Endpoints log metadata only.
- Never write private keys, API key secrets, tokens or `.env` content to the repository, logs, SQLite or agent memory.
- Ollama and other engines stay on `127.0.0.1`. Adapters call only engine URLs from their own config.
- Model output is untrusted input to the site's workflows.

## Build and test

| Task | Command |
|---|---|
| .NET build | `dotnet build McpBridge.slnx` (C# + Node), or `McpBridge.DotNet.slnx` (C# only) |
| .NET tests | `dotnet test McpBridge.DotNet.slnx` |
| Node install | `pnpm install` (from `src/node`) |
| Node build and tests | `pnpm -r build` and `pnpm -r test` |
| Proto codegen (TS) | `pnpm --dir src/node gen` |
| E2E (Playwright) | `cd tests/e2e && pnpm install && pnpm test:connector-host` (UI-bearing apps only; see `tests/e2e/README.md`) |
| Mirror check | `node scripts/check-agent-mirror.mjs` |

Visual Studio 2026 opens `McpBridge.slnx` (C# projects and the Node workspace as a JavaScript project). VS Code opens `mcp-bridge.code-workspace` with the C# Dev Kit.

## Writing style for specs and code comments

- Mark guesses with **[ASSUMPTION]** and list them in the spec's Open questions.
- Use the glossary names: EC, EMCPC, EMCPB, EMCH, LMCPC, LC, LCP, LEM, CERT.
- Requirement ids: `FR-<feature>-NN`. Task ids: `T<feature>-NNN`. Reference both in commit messages.
