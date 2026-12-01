---
applyTo: "src/dotnet/**,tests/dotnet/**,**/*.cs,**/*.csproj,*.props"
---

# .NET code (C#)

- Target `net10.0` and `net11.0` with C# 14 (`LangVersion` `14.0`); released apps use `net10.0`, and `McpBridgeLtsOnly=true` builds `net10.0` alone (ADR 0026). Until the tasks in `specs/012-dotnet-11-targets/` are done, the build still targets `net10.0` only. Nullable enabled, warnings as errors. Central package versions live in `Directory.Packages.props`; never put a `Version` on a `PackageReference`.
- Projects: `McpBridge.SharedKernel`, `McpBridge.Protocol`, `McpBridge.Domain`, `McpBridge.Application`, `McpBridge.Infrastructure`, and the hosts `McpBridge.Bridge.Host` (EMCPB), `McpBridge.Connector.Host` (LMCPC + local UI), `McpBridge.Client.Host` (EMCPC), `McpBridge.LocalClient.LlmEngine` (LC; client compatibility comes from engine plugins, ADR 0018), `McpBridge.Cli`.
- Folders inside a layer project: `<Context>/<Feature>/`. Namespaces follow folders, for example `McpBridge.Application.Trust.IpApprovals.ApprovePrefix`.
- Domain: aggregates, entities and value objects only. No I/O, no `DateTime.UtcNow` (use `IClock`), no logging, no exceptions for business rules (return `Result`).
- Application: one command or query per feature folder, a handler, and ports (interfaces) it needs. No reference to Infrastructure.
- Infrastructure: implements ports. Cryptographic primitives only through maintained libraries (libsodium, NSec); never hand-written primitives. `Noise.NET` is vendored and retargeted to `net10.0` at `src/dotnet/vendor/Noise/` (`ProjectReference`, not a NuGet package — upstream is unmaintained; see ADR 0015), not `dotnet add package Noise.NET`.
- Tests mirror the source path: `tests/dotnet/McpBridge.Domain.Tests/Trust/IpApprovals/...`. `McpBridge.Architecture.Tests` enforces the layer and context rules; keep it green.
- CRC-32C: `System.IO.Hashing.Crc32` is IEEE CRC-32, not Castagnoli. Use `McpBridge.Infrastructure.Integrity.Crc32C`.
