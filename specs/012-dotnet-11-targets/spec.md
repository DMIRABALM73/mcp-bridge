# Feature spec: .NET 11 and .NET 10 LTS targets with C# 14

Feature: `012-dotnet-11-targets` · Status: Draft · Milestone: M1 [ASSUMPTION] · Bounded contexts: none (build configuration) · Owner: David · Created: 2026-12-01
Protocol sections: [C# bindings](../../docs/protocol/mcpbridge-protocol-v0.3.md#c-bindings-emcpb-emcpc-and-net-local-side) · Decision: [ADR 0026](../../docs/adr/0026-target-net-11-and-keep-net-10-lts-and-csharp-14.md)

## Summary

The C# code moves to .NET 11 and keeps working on .NET 10, the long-term support release, with C# 14 on both. A contributor who has only the .NET 10 SDK can still build and test the .NET 10 target. Released apps use .NET 10.

## Clarifications

### Session 2026-12-01

- Q: Should every project target both versions, the apps included? → A: Yes (FR-012-01).
- Q: Is an explicit switch acceptable for a machine with only the .NET 10 SDK? → A: Yes (FR-012-03).
- Q: Which version do released apps use? → A: .NET 10 (FR-012-05).

## User stories

### US1 - A maintainer builds and tests on both versions (P1)

A maintainer runs the usual build and test commands and learns whether the code works on .NET 10 and on .NET 11.

**Why this priority:** it is the goal of the change.

**Independent test:** one build and one test run report results for both versions.

**Acceptance scenarios**

1. Given a machine with the .NET 11 SDK and both runtimes, when the maintainer builds and tests, then every C# project is built for both versions and its tests run on both.
2. Given code that needs a language version later than C# 14, when it is built for either version, then the build fails.

### US2 - A contributor with only the .NET 10 SDK keeps working (P1)

A contributor sets one documented switch and builds and tests the .NET 10 target.

**Why this priority:** .NET 10 compatibility is a condition of the move.

**Independent test:** build and test with the .NET 10 SDK as the only one in use.

**Acceptance scenarios**

1. Given only the .NET 10 SDK and the switch, when the contributor builds and tests, then both succeed for .NET 10.
2. Given only the .NET 10 SDK and no switch, when the contributor builds, then the build fails and names the unsupported version.

### US3 - An operator receives apps on the long-term support release (P2)

An operator gets apps that run on .NET 10.

**Why this priority:** nothing is released yet.

**Independent test:** follow the documented release steps and check which runtime each app needs.

**Acceptance scenarios**

1. Given the documented release steps, when an app is published, then it needs the .NET 10 runtime and not .NET 11.

## Edge cases

- The switch is set on a machine with the .NET 11 SDK: only .NET 10 is built.
- A newer .NET 11 analyzer reports something that .NET 10 does not: it is fixed, or the suppression says why.
- A dependency does not support one of the two versions: the work stops and the owner decides.
- A .NET 11 API has no .NET 10 equivalent: it is not used, unless a later decision allows separate code.

## Functional requirements

| Id | Requirement |
|---|---|
| FR-012-01 | Every C# project, apps, tests and copied libraries included, MUST build for .NET 10 and .NET 11, and every test project MUST pass on both. |
| FR-012-02 | Both versions MUST be compiled as C# 14, whichever supported SDK is installed. |
| FR-012-03 | With only the .NET 10 SDK, one documented switch MUST let a contributor build and test the .NET 10 target. |
| FR-012-04 | Without that switch, a build with only the .NET 10 SDK MUST fail with an error that names the unsupported version. It MUST NOT silently build less. |
| FR-012-05 | Released apps MUST use .NET 10. |
| FR-012-06 | The shared test vectors, and the copied handshake library's tests and published vectors, the long hash tests included, MUST pass before the change and on both versions after it. |
| FR-012-07 | Automated checks MUST build and test both versions on Linux and Windows, and MUST include a run that uses only the .NET 10 SDK. |
| FR-012-08 | Contributor documents MUST say how to build, test, run and publish with two versions. |
| FR-012-09 | The crypto compliance register and the handshake library's security notice MUST record the versions that the cryptographic code is built and tested for. |

## Key entities

- **Target version:** a .NET version that the C# code is built for.
- **.NET 10 only switch:** the explicit setting that limits a build to .NET 10.

## Success criteria

| Id | Measure |
|---|---|
| SC-012-01 | With the .NET 11 SDK: 0 build errors and 0 failed tests, on both versions. |
| SC-012-02 | With only the .NET 10 SDK and the switch: 0 build errors and 0 failed tests. |
| SC-012-03 | On each version, at least as many tests pass as in the baseline taken before the change, and no new test is skipped. |
| SC-012-04 | 100% of published apps need the .NET 10 runtime. |

## Out of scope

- Using .NET 11 APIs or C# 15 features.
- The other modernizations in [spec 011](../011-csharp-standards/spec.md). Its language version point (change guide F-4) is resolved here.
- The security findings and behaviour defects in the change guide.
- A release pipeline. None was found in the repository.
- The Node stack.

## Open questions

- [ASSUMPTION] This work belongs to milestone M1.
- [ASSUMPTION] Documented publish steps are enough for FR-012-05 until a release pipeline exists.
