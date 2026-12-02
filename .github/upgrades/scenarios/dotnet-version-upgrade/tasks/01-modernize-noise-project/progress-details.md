# 01-modernize-noise-project Progress

## Changed
- Added project-specific net11.0 target override to src/dotnet/vendor/Noise/Noise.csproj.
- Added project-specific net11.0 target override to the directly referenced src/dotnet/vendor/Noise.Tests/Noise.Tests.csproj.
- Preserved Directory.Build.props as net10.0 for repository-wide projects; no shared project settings changed.

## Validation
- Noise.csproj: build succeeded.
- Noise.Tests project: 16 tests discovered; 14 passed; 2 skipped; 0 failed.
- No package incompatibilities or binary API changes found by assessment.

## Assessment Findings Addressed
- Mandatory TFM change from net10.0 to net11.0.
- Two potential NotSupportedException behavioral occurrences in Aes256Gcm.cs were reassessed and covered by the existing test run with no failures.
