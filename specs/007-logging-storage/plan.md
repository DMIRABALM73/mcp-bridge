# Plan: Logging and storage

Spec: [spec.md](spec.md) · Milestone: M1 · Stacks: C# (.NET 10, .NET 11), TypeScript (Node 22)

## Summary

Implements FR-007-01 to FR-007-14 in the Operations context(s). Domain rules are written once per stack with identical tests; wire behaviour is pinned by `testvectors/`.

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
| VIII. Observable without leaking | yes | Log lines carry `ip_ref`, so erasing the clear IP keeps the chain verifiable (ADR 0034, Proposed) |
| IX. Honest about guesses | yes |  |
| X. Comments and documentation earn their place | yes |  |
| XI. Clean by default, never clever | yes |  |
| XII. Formal, named standards; never a guessed one | yes |  |
| XIII. Vendoring is a last resort, and it's never silent | yes | No vendored dependency in this feature |
| XIV. Agnostic by design: products are references, never targets | yes |  |

## Context and layer mapping

| Requirement | Context | Layer | C# location | TypeScript location |
|---|---|---|---|---|
| FR-007-01..03, 12, 13 | Operations | Infrastructure | `src/dotnet/McpBridge.Infrastructure/Logging/JsonlDailyLog.cs, HmacChain.cs` | `packages/core/src/infrastructure/logging/` |
| FR-007-04 | Operations | Domain | `src/dotnet/McpBridge.Domain/Operations/Logging/LogEventName.cs` | `src/node/packages/core/src/domain/operations/logging/` |
| FR-007-05..07, 09, 14 | Operations | Infrastructure | `src/dotnet/McpBridge.Infrastructure/Persistence/Sqlite/` | `packages/core/src/infrastructure/persistence/` |
| FR-007-08 | Trust | Infrastructure | `src/dotnet/McpBridge.Infrastructure/Secrets/` | `packages/core/src/infrastructure/secrets/` |

## Data model

See [data-model.md](data-model.md).

## Research and decisions

| Topic | Decision | Why | Alternatives |
|---|---|---|---|
| C# logging | Serilog File sink (`rollingInterval: Day`, `fileSizeLimitBytes: 5242880`, `rollOnFileSizeLimit: true`) with a custom HMAC enricher | Meets the cap and naming with small glue | Own writer |
| Node logging | `pino` + `pino-roll` (`frequency: 'daily'`, `size: '5m'`) | Fast, rolling built in | winston |

## Risks

- A library change updates this plan and `Directory.Packages.props` / `package.json` together.
