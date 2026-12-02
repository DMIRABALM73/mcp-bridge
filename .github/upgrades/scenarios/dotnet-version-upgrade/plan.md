# .NET Version Upgrade Plan

## Overview

**Target**: Retarget the Noise class library from net10.0 to net11.0.
**Scope**: One SDK-style project: src/dotnet/vendor/Noise/Noise.csproj.

## Upgrade Options

| Option | Selected | Why |
|--------|----------|-----|
| Upgrade Strategy | Top-Down | User-selected incremental strategy for the project-scoped modernization. |

## Tasks

### 01-modernize-noise-project: Modernize and validate the Noise project

Retarget src/dotnet/vendor/Noise/Noise.csproj to net11.0, verify the project SDK and toolchain prerequisites, address any source-incompatible or behavioral issues found in the assessment, restore dependencies, and run the focused project build and test coverage available for the Noise implementation. The assessment identifies no package incompatibilities or binary-incompatible APIs; two low-impact behavioral changes involve NotSupportedException. The project is already SDK-style and has no internal project dependencies.

**Done when**: Noise.csproj targets net11.0, the Noise project and its relevant tests build successfully, and no scoped modernization changes leave compilation or test failures.
