# ADR 0011: Target .NET 10 LTS and Visual Studio 2026

Status: Superseded by [ADR 0026](0026-target-net-11-and-keep-net-10-lts-and-csharp-14.md) · Date: 2026-11-25 · Source: Repository setup, 2026-11-25

## Decision

The protocol doc originally said .NET 8 or later. The repository targets `net10.0` (LTS) with `global.json` rolling forward to newer SDKs, an `.slnx` solution for Visual Studio 2026 and the VS Code C# Dev Kit, and central package management.

## Consequences

- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
- See the protocol text in [docs/protocol](../protocol/mcpbridge-protocol-v0.3.md) for the normative detail.
