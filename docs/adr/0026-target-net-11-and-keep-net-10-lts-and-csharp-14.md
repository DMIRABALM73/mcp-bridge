# ADR 0026: Target .NET 11, keep .NET 10 LTS and C# 14

Status: Accepted · Date: 2026-12-01 · Source: David, 2026-12-01 · Supersedes [ADR 0011](0011-target-net-10-lts-and-visual-studio-2026.md)

## Context

The goal is to move the C# code to .NET 11. Compatibility with .NET 10, the current LTS release, and with C# 14 is still needed. ADR 0011 fixes the target at `net10.0` and says that reopening it needs a new ADR.

- .NET 11 is a standard-term release. Microsoft's [releases and support page](https://learn.microsoft.com/en-us/dotnet/core/releases-and-support) is the authority for support dates. When checked through a web search on 2026-12-01, .NET 10 and .NET 11 were both supported until November 2028.
- A `net11.0` target [defaults to C# 15](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-versioning).
- The .NET 10 SDK cannot build a `net11.0` target (error NETSDK1045).
- `LangVersion` is `latest` today, so the C# version depends on the installed SDK.

## Decision

1. Every C# project, apps and copied libraries included, targets `net10.0` and `net11.0`.
2. `LangVersion` is `14.0` for both targets. No C# 15 feature is used. `latest` is no longer used.
3. Building both targets needs the .NET 11 SDK. A machine with only the .NET 10 SDK sets the property `McpBridgeLtsOnly=true`, as an environment variable or on the command line, to build and test `net10.0` alone.
4. `global.json` stays at `10.0.100` with `latestMajor`.
5. From ADR 0011, unchanged: Visual Studio 2026 and the VS Code C# Dev Kit, the `.slnx` solutions and central package management.
6. Released apps use `net10.0`, the LTS release.

```xml
<TargetFrameworks>net10.0;net11.0</TargetFrameworks>
<TargetFrameworks Condition="'$(McpBridgeLtsOnly)' == 'true'">net10.0</TargetFrameworks>
<LangVersion>14.0</LangVersion>
```

## Options not chosen

| Option | Reason |
|---|---|
| Target `net11.0` only | Drops .NET 10. |
| Keep `net10.0` only and build with the .NET 11 SDK | Produces no .NET 11 build. |
| Choose the targets from the SDK version in `Directory.Build.props` | Tried: the version property is empty there with SDK 10.0.402, and the build fails. |
| Set the targets in `Directory.Build.targets` | Tried: too late in the build; both SDKs fail with an empty `TargetFramework`. |

## Evidence

A two-project scratch solution (a library and a console app), on Windows with SDK 11.0.100 and 10.0.402:

| SDK | `McpBridgeLtsOnly` | Result |
|---|---|---|
| 11.0.100 | not set | Both targets build; the app runs on 10.0.15 and 11.0.0 |
| 11.0.100 | `true` | `net10.0` builds and runs |
| 10.0.402 | `true` | `net10.0` builds and runs |
| 10.0.402 | not set | NETSDK1045 |

`LangVersion` evaluated to `14.0` for both targets with SDK 11.0.100. Not yet tried: this repository's solutions, its packages and analyzers on `net11.0`, tests, Visual Studio 2026, Linux and CI.

## What changes with this decision

| Where | Change |
|---|---|
| Constitution VI | Amended in 2.8.0 to state both targets, C# 14, the switch and the release target. |
| Constitution XII, FR-011-01 | No change: .NET 10 and C# 14 stay the minimum standards. Constitution VI and this record keep the language at C# 14. |
| SC-011-02 (spec 011) | Say that the .NET 10 SDK run uses `McpBridgeLtsOnly=true` and covers `net10.0`. |
| Change guide F-4, `TODO(F-4)`, T011-009 | Set `LangVersion` to `14.0` instead of removing it; removing it would give `net11.0` C# 15. |
| Protocol, C# bindings | "Target .NET 10 LTS or later" still holds. Point it to this record. |
| `CLAUDE.md`, `src/dotnet/CLAUDE.md`, the tech lead agent | Name both targets and C# 14, and change each Copilot mirror with it. |
| `README.md`, the stack line in the spec plans | Name both targets. |
| CI | It installs the SDK from `global.json`. Install both SDKs explicitly, build both targets, and add a run with only the .NET 10 SDK and the switch. |
| Copied Noise library (ADR 0015, Constitution XIII) | Run its tests and published vectors on both targets, the two long hash tests included. Update the crypto compliance register and its security notice. |
| ADR 0011 and the ADR index | Mark 0011 as superseded. |

## Consequences

- Each change is built and tested twice, and a .NET 11 API needs conditional code or cannot be used.
- `dotnet run` and `dotnet publish` need a chosen framework for a host that has two targets.
- Output paths keep the framework folder name, so paths that name `net10.0` keep working.
- Code lands only after a spec and tasks cover it (Constitution I).

## Approval

On 2026-12-01 the owner approved both targets for every project, apps included; the explicit switch for machines with only the .NET 10 SDK; and `net10.0` for released apps.

Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
