# Plan: C# modernization to .NET 10 and C# 14 standards

Spec: [spec.md](spec.md) · Stacks: C# (.NET 10, .NET 11)

## Summary

Phase 1 modernizes the copied Noise library, which has no first-party users yet, so renaming it costs least now. Phase 2 resolves the first-party `TODO(<id>)` markers. Phase 3 covers IPv6. Each phase keeps its own change record.

## Constitution check

| Principle | Met | How |
|---|---|---|
| I. Spec first | yes | This spec, plan and task list |
| VII. Test first | yes | Existing tests and published vectors run before and after |
| X, XI. Comments | yes | Change notices only on copied code, as 2.7.0 allows |
| XII. Standards and record | yes | `src/dotnet/vendor/MODERNIZATION.md` for the copied library |
| XIII. Vendoring | yes | Upstream commit and prior repository commit named; notices, README, register and security notice updated |

## Context and layer mapping

| Requirements | Where |
|---|---|
| FR-011-01..07 (phase 1) | `src/dotnet/vendor/Noise/`, `src/dotnet/vendor/Noise.Tests/` |
| FR-011-01..03 (phase 2) | `src/dotnet/McpBridge.*`, `tests/dotnet/` |
| FR-011-08 (phase 3) | Bridge and connector hosts, `Endpoints/EngineConnections` |

## Data model

None.

## Contracts

The library's public type names change. No first-party code uses them. The wire format does not change.

## Research and decisions

| Topic | Decision | Why | Not chosen |
|---|---|---|---|
| Mechanical changes | Apply with the .NET code-style fixers, limited to listed rules | The fixers are behaviour-preserving and repeatable | Hand edits |
| Indentation | Keep the upstream tabs, stated in the vendor `.editorconfig` | A tab-to-space pass would add noise to every line of the history | Re-indent with spaces |
| Result types | Positional `readonly record struct` | Existing three-part deconstruction still compiles | Classes; keeping tuples |
| Each framework API swap | Adopt only when behaviour is unchanged and guards still work | FR-011-03 and FR-011-07 | Adopting every analyzer suggestion |
| Verification | Vectors, the two skipped hash tests, public API comparison, and removal of each native-call check | Covers behaviour, surface and guards | Build only |

## Risks

- A rewrite of cryptographic code can change behaviour silently. The published vectors compare bytes for every X25519 suite.
- Re-merging with upstream now depends on the change record.
