# Plan: OpenAI-compatible engine plugins (desktop LLM clients)

Spec: [spec.md](spec.md) · Milestone: M2 (parity adapter) · Stacks: C# (.NET 10, .NET 11), TypeScript (Node 22)

## Summary

Implements FR-010-01 to FR-010-08 in the Endpoints, Messaging context(s), as the `openai-compatible` driver and per-client plugin specs on the plugin system of `008-llm-engine-adapter` (ADR 0018). Dispatch, availability and jobs are reused unchanged.

## Constitution check

| Principle | Complies | Notes |
|---|---|---|
| I. Spec first | yes |  |
| II. Trust is cryptographic | yes | Identity only from Noise + identity payload |
| III. The bridge cannot read | yes | No payload access in bridge paths |
| IV. Humans decide | yes |  |
| V. Domain-driven, layered and traceable structure | yes | No new Domain code; see mapping below |
| VI. One wire, two stacks | yes | Vectors listed in tasks |
| VII. Test first | yes |  |
| VIII. Observable without leaking | yes |  |
| IX. Honest about guesses | yes | Per-client field shapes marked [ASSUMPTION] in spec.md |
| X. Comments and documentation earn their place | yes |  |
| XI. Clean by default, never clever | yes | Reuses FR-008-08..12 domain logic rather than duplicating it |
| XII. Formal, named standards; never a guessed one | yes |  |
| XIII. Vendoring is a last resort, and it's never silent | yes | No vendored dependency in this feature |
| XIV. Agnostic by design: products are references, never targets | yes | Named for the API format; no client product is required |

## Context and layer mapping

| Requirement | Context | Layer | C# location | TypeScript location |
|---|---|---|---|---|
| FR-010-01..06, 08 | Endpoints | Infrastructure (driver) | `src/dotnet/McpBridge.Infrastructure/Endpoints/EnginePlugins/` | `packages/core/src/infrastructure/endpoints/engine-plugins/` |
| FR-010-02 | Endpoints | Configuration | `plugins/engines/` | `plugins/engines/` |
| FR-010-07 | Endpoints | Application (reuse only) | `src/dotnet/McpBridge.Application/Endpoints/Availability/DispatchJob/` (no changes) | `src/node/packages/core/src/application/endpoints/availability/` (no changes) |

## Data model

See [data-model.md](data-model.md).

## Contracts

- [Spec 008's tool contract](../008-llm-engine-adapter/contracts/tools.json); this feature adds no tools or names

## Research and decisions

| Topic | Decision | Why | Alternatives |
|---|---|---|---|
| Client HTTP | The 008 guarded connection against the paths in the plugin spec | One address rule and one HTTP path for every client; the OpenAI chat-completions shape is the lowest common denominator across desktop LLM clients | A per-client SDK for each target (more surface, more maintenance) |
| Capability differences | A plugin spec per client lists its operations and abort support | Refusing when the connection is made is cheaper and clearer than probing at call time | Runtime capability probing per call |

## Risks

- A library change updates this plan and `Directory.Packages.props` / `package.json` together.
- Every per-client plugin spec is confirmed against the real client during the spike, not assumed from documentation.
