# 01-modernize-noise-project: Modernize and validate the Noise project

Retarget src/dotnet/vendor/Noise/Noise.csproj to net11.0, verify the project SDK and toolchain prerequisites, address any source-incompatible or behavioral issues found in the assessment, restore dependencies, and run the focused project build and test coverage available for the Noise implementation.

## Scope Inventory
- Project affected: src/dotnet/vendor/Noise/Noise.csproj
- Direct test project: src/dotnet/vendor/Noise.Tests/Noise.Tests.csproj
- Framework setting: Directory.Build.props defines net10.0 centrally; project-specific net11.0 overrides avoid changing every repository project.
- Package actions: libsodium 1.0.22 has no assessment incompatibility.
- API findings: Project.0002 requires the TFM change; Api.0003 reports two behavioral occurrences of T:System.NotSupportedException in Aes256Gcm.cs at line 25.
- Test baseline: xUnit test project references Noise.csproj and must target net11.0 to remain compatible with the upgraded library.
- No stubs found under src/dotnet/vendor/Noise.
- Decomposition: atomic; one library, one direct test project, no package replacements or internal dependency chain.

**Done when**: Noise.csproj and Noise.Tests.csproj target net10.0;net11.0, the Noise project and relevant tests build successfully, and no scoped modernization changes leave compilation or test failures.
