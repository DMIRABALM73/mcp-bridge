# ADR 0020: The local UI listens on IPv4 and IPv6 loopback

Status: Accepted · Date: 2026-11-30 · Source: David, 2026-11-30

## Context

The protocol served the connector's local UI on `127.0.0.1` only. IPv6 support is an expected outcome, and a listener on `127.0.0.1` does not accept the IPv6 loopback address.

The owner's reason: IPv6 is needed for local IoT cases, where a client runs on a small single-board computer.

## Decision

The local UI is served on loopback only, on both `127.0.0.1` and `::1`, or on a Unix socket. It never answers on any other address. A host without IPv6 keeps working on IPv4. The protocol text and spec 006 (FR-006-10) say so. The Admin service listener is unchanged.

## What this covers, and what it does not

- **Covered:** the local UI on the computer that runs the connector, including a small single-board computer, reached over either loopback address.
- **Not covered:** a client on a **separate** device. Loopback never answers it. The protocol connects such a client through the Local Client Event Poll over a trusted local network with authenticated TLS (protocol, Local client event poll), which this record does not change. That listener is not built yet; spec 005 holds the open question about IPv6 for it.

## Consequences

- The connector's listener and its tests change (spec 011, T011-010). A test shows that both loopback addresses answer and that no other address does.
- Reaching the UI remotely still needs an SSH tunnel or the operator's own VPN, and login is unchanged.
- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
