# ADR 0014: Engine host defaults to loopback, configurable per engine

Status: Superseded by [ADR 0017](0017-engine-addresses-loopback-or-private-network.md) · Date: 2026-11-25 · Source: David, 2026-11-25

## Decision

An engine adapter's target defaults to `127.0.0.1` for most deployments (a single-machine setup), but the host is per-adapter config, not hardcoded: a deployment MAY point an adapter at another private-network address — a dedicated inference box on the same LAN, or a desktop client fronting a subscription on another machine — when the engine does not run on the same host as the connector. The address MUST stay private (never a public address), and the adapter MUST still call only the engine URL from its own config, never one taken from a request or model output (SSRF guard unchanged).

This narrows the absolute reading of the prior rule (that every engine stays on `127.0.0.1`), which did not account for an engine on a separate device on the operator's own network.

## Consequences

- `CLAUDE.md` and `.github/copilot-instructions.md` security rules are updated to state the loopback default and the private-network exception together.
- `specs/008-llm-engine-adapter/spec.md` (FR-008-03) reflects the same rule.
- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
- See the protocol text in [docs/protocol](../protocol/mcpbridge-protocol-v0.3.md) for the normative detail.
