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
| V. DDD boundaries | | |
| VI. Layered-feature structure | | |
| VII. One wire, two stacks | | |
| VIII. Test first | | |
| IX. Observable without leaking | | |
| X. Honest about guesses | | |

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
