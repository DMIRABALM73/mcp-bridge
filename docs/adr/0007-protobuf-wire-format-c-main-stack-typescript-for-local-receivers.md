# ADR 0007: Protobuf wire format, C# main stack, TypeScript for local receivers

Status: Accepted · Date: 2026-11-25 · Source: David, 2026-11-25

## Decision

One proto3 package `mcpbridge.v1`. C# (.NET) for bridge and external side; TypeScript on Node for LMCPC, LC and Node-only hosts. Shared byte-level test vectors gate interop.

## Consequences

- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
- See the protocol text in [docs/protocol](../protocol/mcpbridge-protocol-v0.3.md) for the normative detail.
