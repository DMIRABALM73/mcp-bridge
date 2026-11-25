# Plan: Ollama engine adapter, availability and cloud fallback

Spec: [spec.md](spec.md) · Milestone: M1 (C# adapter), M2 (Node adapter, fallback) · Stacks: C# (.NET 10), TypeScript (Node 22)

## Summary

Implements FR-008-01 to FR-008-12 in the Endpoints, Messaging context(s). Domain rules are written once per stack with identical tests; wire behaviour is pinned by `testvectors/`.

## Constitution check

| Principle | Complies | Notes |
|---|---|---|
| I. Spec first | yes |  |
| II. Trust is cryptographic | yes | Identity only from Noise + identity payload |
| III. The bridge cannot read | yes | No payload access in bridge paths |
| IV. Humans decide | yes |  |
| V. DDD boundaries | yes |  |
| VI. Layered-feature structure | yes | See mapping below |
| VII. One wire, two stacks | yes | Vectors listed in tasks |
| VIII. Test first | yes |  |
| IX. Observable without leaking | yes |  |
| X. Honest about guesses | yes |  |

## Context and layer mapping

| Requirement | Context | Layer | C# location | TypeScript location |
|---|---|---|---|---|
| FR-008-01..07 | Endpoints | Host (LC) | `src/dotnet/McpBridge.LocalClient.Ollama/Features/` | `packages/lc-ollama/src/` |
| FR-008-08..11 | Endpoints | Domain + Application | `src/dotnet/McpBridge.Domain/Endpoints/Availability/, src/dotnet/McpBridge.Application/Endpoints/Availability/DispatchJob/` | `src/node/packages/core/src/domain/endpoints/availability/, src/node/packages/core/src/application/endpoints/availability/` |
| FR-008-12 | Endpoints | Infrastructure (site) | `n/a (Node only)` | `packages/emcpc/src/jobs/` |

## Data model

See [data-model.md](data-model.md).

## Contracts

- [contracts/tools.json](contracts/tools.json)

## Research and decisions

| Topic | Decision | Why | Alternatives |
|---|---|---|---|
| Ollama client | Plain HTTP (`HttpClient`, `fetch`) against `/api/chat`, `/api/generate`, `/api/embed`, `/api/tags` | Small surface, no SDK lock-in | ollama-js, OllamaSharp |

## Risks

- Library choices marked [ASSUMPTION] are confirmed in the M1 spike week; a change updates this plan and `Directory.Packages.props` / `package.json` together.
