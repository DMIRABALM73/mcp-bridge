# ADR 0010: Reference deployment: shared-host site + home LLM engine

Status: Accepted · Date: 2026-11-25 · Source: David, 2026-11-25

## Decision

Mode B with the bridge in the site's own Node 22 process (worker thread holding the keys); home connector dials out over WebSocket. Home offline marks the endpoint offline and switches jobs to a configured cloud option; `localOnly` jobs never switch. First release is server-side workflows only.

## A reference, not a target

This deployment describes a class of host (shared or managed hosting that runs one application stack) and a class of engine (privately hosted). The [reference deployment](../reference/host-llm-engine-client.md#reference-example) names one example of each. Neither is a requirement (Constitution XIV; David, 2026-11-26).

## Consequences

- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
- See the protocol text in [docs/protocol](../protocol/mcpbridge-protocol-v0.3.md) for the normative detail.
