# Plan: Deployment: shared-host site with in-process bridge (mode B)

Spec: [spec.md](spec.md) · Milestone: M3 (after spike) · Stacks: C# (.NET 10, .NET 11), TypeScript (Node 22)

## Summary

Implements FR-009-01 to FR-009-09 in the Channel, Operations (hosting) context(s). Domain rules are written once per stack with identical tests; wire behaviour is pinned by `testvectors/`.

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
| XIV. Agnostic by design: products are references, never targets | yes | Eligibility is decided by application stack, never by provider |

## Context and layer mapping

| Requirement | Context | Layer | C# location | TypeScript location |
|---|---|---|---|---|
| FR-009-01 | Operations | Tooling | `n/a` | `src/node/tools/shared-host-spike/` |
| FR-009-02, 03 | Channel | Infrastructure | `n/a` | `packages/bridge/src/host/worker.ts, packages/emcpc/src/infrastructure/worker-link.ts` |
| FR-009-04..06 | Operations | Infrastructure | `n/a` | `packages/bridge/src/infrastructure/` |
| FR-009-07 | Channel | Infrastructure | `n/a` | `packages/bridge/src/infrastructure/transport/websocket/` |
| FR-009-09 | Hosts | Config | `src/dotnet/McpBridge.Bridge.Host/appsettings.json` | `examples/shared-host/` |

## Research and decisions

| Topic | Decision | Why | Alternatives |
|---|---|---|---|
| Worker isolation | `node:worker_threads` with a `MessagePort` carrying only MCP JSON-RPC and admin calls | Keeps keys out of the main thread's heap | Child process (stronger, may be blocked on managed hosting) |

## Risks

- A library change updates this plan and `Directory.Packages.props` / `package.json` together.
