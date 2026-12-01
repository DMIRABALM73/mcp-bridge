# Plan: <name>

Spec: [spec.md](spec.md) · Milestone: M? · Stacks: C# / TypeScript

## Summary

<The technical approach in a paragraph.>

## Constitution check

| Principle | Complies | Notes |
|---|---|---|
| I. Spec first | yes / no | |
| II. Trust is cryptographic | | |
| III. The bridge cannot read | | |
| IV. Humans decide | | |
| V. Domain-driven, layered and traceable structure | | |
| VI. One wire, two stacks | | |
| VII. Test first | | |
| VIII. Observable without leaking | | |
| IX. Honest about guesses | | |
| X. Comments and documentation earn their place | | |
| XI. Clean by default, never clever | | |
| XII. Formal, named standards; never a guessed one | | |
| XIII. Vendoring is a last resort, and it's never silent | | |
| XIV. Agnostic by design: products are references, never targets | | |
| XV. Change control follows the project stage | | |

## Context and layer mapping

| Requirement | Context | Layer | C# location | TypeScript location |
|---|---|---|---|---|
| FR-NNN-01 | Trust | Domain | `src/dotnet/McpBridge.Domain/Trust/<Feature>/` | `src/node/packages/core/src/domain/trust/<feature>/` |

## Data model

See [data-model.md](data-model.md).

## Contracts

See [contracts/](contracts/).

## Research and decisions

| Topic | Decision | Why | Alternatives |
|---|---|---|---|

## Risks

- <...>
