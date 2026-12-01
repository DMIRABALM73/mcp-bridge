# Plan: End-to-end sessions: sealing, rekey and resume

Spec: [spec.md](spec.md) · Milestone: M1 · Stacks: C# (.NET 10, .NET 11), TypeScript (Node 22)

## Summary

Implements FR-004-01 to FR-004-10 in the Channel, Messaging context(s). Domain rules are written once per stack with identical tests; wire behaviour is pinned by `testvectors/`.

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
| XIV. Agnostic by design: products are references, never targets | yes |  |

## Context and layer mapping

| Requirement | Context | Layer | C# location | TypeScript location |
|---|---|---|---|---|
| FR-004-01..03 | Channel | Application | `src/dotnet/McpBridge.Application/Channel/Sessions/OpenSession/, AcceptSession/` | `src/node/packages/core/src/application/channel/sessions/` |
| FR-004-04 | Channel | Domain | `src/dotnet/McpBridge.Domain/Channel/Sessions/ChannelName.cs` | `src/node/packages/core/src/domain/channel/sessions/channel-name.ts` |
| FR-004-05..07 | Channel | Domain + Infrastructure | `src/dotnet/McpBridge.Domain/Channel/Sessions/BridgedSession.cs, src/dotnet/McpBridge.Infrastructure/Crypto/Noise/SealedChannel.cs` | `src/node/packages/core/src/domain/channel/sessions/bridged-session.ts` |
| FR-004-08 | Channel | Application | `src/dotnet/McpBridge.Application/Channel/Sessions/ResumeSession/` | `src/node/packages/core/src/application/channel/sessions/resume-session/` |
| FR-004-09, 10 | Channel | Tests | `tests/dotnet/McpBridge.Interop.Tests/` | `packages/core/test/interop/` |

## Data model

See [data-model.md](data-model.md).

## Research and decisions

| Topic | Decision | Why | Alternatives |
|---|---|---|---|
| Rekey trigger | Count messages and bytes per direction in `BridgedSession` | Domain owns the rule; infrastructure only calls `Rekey()` | Time-based rekey |

## Risks

- A library change updates this plan and `Directory.Packages.props` / `package.json` together.
