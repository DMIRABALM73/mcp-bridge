# Plan: .NET 11 and .NET 10 LTS targets with C# 14

Spec: [spec.md](spec.md) · Milestone: M1 [ASSUMPTION] · Stacks: C# (.NET 10, .NET 11)

## Summary

`Directory.Build.props` replaces its single target with `net10.0;net11.0`, limits it to `net10.0` when `McpBridgeLtsOnly` is `true`, and sets `LangVersion` to `14.0` ([ADR 0026](../../docs/adr/0026-target-net-11-and-keep-net-10-lts-and-csharp-14.md)). No project file sets its own target. The rest of the work is proof: a baseline, both targets, the SDK 10 run, the cryptographic vectors and CI.

```xml
<TargetFrameworks>net10.0;net11.0</TargetFrameworks>
<TargetFrameworks Condition="'$(McpBridgeLtsOnly)' == 'true'">net10.0</TargetFrameworks>
<LangVersion>14.0</LangVersion>
```

## Constitution check

| Principle | Complies | Notes |
|---|---|---|
| I. Spec first | yes | This spec, plan and task list come before the build change |
| II. Trust is cryptographic | yes | No trust change |
| III. The bridge cannot read | yes | No payload handling change |
| IV. Humans decide | yes | No operator action changes |
| V. Domain-driven, layered and traceable structure | yes | No code moves; architecture tests run on both targets |
| VI. One wire, two stacks | yes | As amended in 2.8.0; the shared vectors run on both targets |
| VII. Test first | yes | The baseline is recorded before the change |
| VIII. Observable without leaking | yes | No logging change |
| IX. Honest about guesses | yes | Assumptions are in the spec's Open questions |
| X. Comments and documentation earn their place | yes | `TODO(F-4)` is removed by the change that resolves it |
| XI. Clean by default, never clever | yes | One switch; no conditional code |
| XII. Formal, named standards; never a guessed one | yes | The language version is explicit, as the C# language versioning guidance advises over `latest` |
| XIII. Vendoring is a last resort, and it's never silent | yes | Vectors before and after; register and security notice updated |
| XIV. Agnostic by design: products are references, never targets | yes | Only technology stacks are named |

## Context and layer mapping

This is build configuration. It belongs to no bounded context, and there is no TypeScript change.

| Requirement | Where |
|---|---|
| FR-012-01..04 | `Directory.Build.props` |
| FR-012-05 | `README.md` publish steps |
| FR-012-06 | `src/dotnet/vendor/Noise.Tests/`, `tests/dotnet/McpBridge.Interop.Tests/` |
| FR-012-07 | `.github/workflows/ci.yml` |
| FR-012-08 | `README.md`, `CLAUDE.md`, `src/dotnet/CLAUDE.md` and their mirrors |
| FR-012-09 | `docs/security/crypto-compliance-register.md`, `docs/security/noise-dotnet.md` |

## Data model

None.

## Contracts

None. The wire format and public APIs do not change.

## Research and decisions

| Topic | Decision | Why | Alternatives |
|---|---|---|---|
| Choosing the targets | Both by default, with an explicit switch | All four SDK and switch cases worked on a scratch solution (ADR 0026, Evidence) | Choosing from the SDK version failed both ways tried |
| Language version | `14.0` | `net11.0` would otherwise use C# 15 | Removing `LangVersion`; `latest` |
| `global.json` | Unchanged | `latestMajor` selects the newest installed SDK | Requiring SDK 11 would break US2 |
| CI with both targets | Install the 10.0 and 11.0 SDKs explicitly | The current job asks only for the `global.json` version | Relying on what the runner image has |
| CI with only SDK 10 | In that job, limit `global.json` to the 10.0 SDK line (`rollForward`: `latestFeature`) and set the switch | With `latestMajor`, an SDK 11 already on the runner would be selected, and the run would prove nothing. The job also prints the SDK version and fails if it is not 10 | Only installing SDK 10 |
| Checking FR-012-02 | A C# 15 construct in a scratch copy must fail on both targets | The scratch test in ADR 0026 only read the property value | Reading the property alone |

## Risks

- Not yet tried on this repository: packages, source generators, analyzers and native libraries on `net11.0`.
- `AnalysisLevel` is `latest-recommended`, so the findings can differ between the two SDKs.
- A host with two targets needs `--framework` for `dotnet run` and `dotnet publish`.
- Visual Studio 2026 and VS Code with two targets are not verified.
- The cryptographic library runs on a new runtime. A difference would show only in tests, so FR-012-06 includes the long hash tests.
