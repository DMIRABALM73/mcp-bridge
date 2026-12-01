# Plan: LLM engine adapter, availability and cloud fallback

Spec: [spec.md](spec.md) · Milestone: M1 (C# adapter), M2 (Node adapter, fallback) · Stacks: C# (.NET 10, .NET 11), TypeScript (Node 22)

## Summary

Implements FR-008-01 to FR-008-12 in the Endpoints, Messaging context(s). Domain rules are written once per stack with identical tests; wire behaviour is pinned by `testvectors/`.

## Constitution check

| Principle | Complies | Notes |
|---|---|---|
| I. Spec first | yes |  |
| II. Trust is cryptographic | yes | Identity only from Noise + identity payload |
| III. The bridge cannot read | yes | No payload access in bridge paths |
| IV. Humans decide | yes |  |
| V. Domain-driven, layered and traceable structure | yes | See mapping below |
| VI. One wire, two stacks | yes | Vectors listed in tasks |
| VII. Test first | yes |  |
| VIII. Observable without leaking | yes |  |
| IX. Honest about guesses | yes |  |
| X. Comments and documentation earn their place | yes |  |
| XI. Clean by default, never clever | yes |  |
| XII. Formal, named standards; never a guessed one | yes |  |
| XIII. Vendoring is a last resort, and it's never silent | yes | No vendored dependency in this feature |
| XIV. Agnostic by design: products are references, never targets | yes | Neutral tool names; client differences live in plugin specs |

## Context and layer mapping

| Requirement | Context | Layer | C# location | TypeScript location |
|---|---|---|---|---|
| FR-008-01, 02, 04..07 | Endpoints | Host (LC) | `src/dotnet/McpBridge.LocalClient.LlmEngine/` | `packages/lc-llm-engine/src/` |
| FR-008-03 | Endpoints | Domain + Infrastructure | `McpBridge.Domain/Endpoints/EngineConnections/, McpBridge.Infrastructure/Endpoints/EngineConnections/` | `core/src/domain/endpoints/engine-connections/, core/src/infrastructure/endpoints/engine-connections/` |
| FR-008-13..18, 20 | Endpoints | Domain + Infrastructure | `McpBridge.Domain/Endpoints/EnginePlugins/, McpBridge.Infrastructure/Endpoints/EnginePlugins/` | `core/src/domain/endpoints/engine-plugins/, core/src/infrastructure/endpoints/engine-plugins/` |
| FR-008-19 | Endpoints | Application (ports) | `McpBridge.Application/Endpoints/EnginePlugins/Ports/` | `core/src/application/endpoints/engine-plugins/` |
| FR-008-08..11 | Endpoints | Domain + Application | `src/dotnet/McpBridge.Domain/Endpoints/Availability/, src/dotnet/McpBridge.Application/Endpoints/Availability/DispatchJob/` | `src/node/packages/core/src/domain/endpoints/availability/, src/node/packages/core/src/application/endpoints/availability/` |
| FR-008-12 | Endpoints | Infrastructure (site) | `n/a (Node only)` | `packages/emcpc/src/jobs/` |

## Data model

See [data-model.md](data-model.md).

## Contracts

- [contracts/tools.json](contracts/tools.json)
- Plugin specs: `plugins/engines/*.json`, schema in `plugins/engines/schema/` (shared by both stacks)
- Shared vectors: `testvectors/engine/`

## Research and decisions

| Topic | Decision | Why | Alternatives |
|---|---|---|---|
| Client compatibility | One plugin interface, factory resolution, two drivers (`openai-compatible`, `json-lines`) and JSON plugin specs (ADR 0018) | A new client of a known format is data, not code | One adapter project per client; drivers loaded from configured assemblies or modules (refused: configuration would run code) |
| Address checking | Check at connect time: .NET `SocketsHttpHandler.ConnectCallback`; Node `node:http` with a guarded `lookup` and a private agent (ADR 0017) | Checking the URL alone allows DNS rebinding; built-ins need no new dependency | Check the URL once; `fetch` (a custom lookup needs an extra dependency) |
| Engine HTTP client | Plain HTTP (`HttpClient`, `fetch`) through the guarded connection; paths come from the plugin spec | Small surface, no SDK lock-in | Engine-specific client SDKs |

## Risks

- A library change updates this plan and `Directory.Packages.props` / `package.json` together.
