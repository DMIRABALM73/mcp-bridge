# ADR 0017: Engine addresses are loopback or private network by default, checked at connect time

Status: Accepted · Date: 2026-11-26 · Source: David, 2026-11-26 (amended the same day at David's review, before first commit: added the opt-in, then the plain-http rule and two metadata addresses) · Supersedes [ADR 0014](0014-engine-host-defaults-to-loopback-configurable-per-engine.md)

## Context

ADR 0014 allowed an engine on another private-network host, but both stacks accepted loopback only. A private engine can sit on an edge network, in a demilitarized zone (DMZ), on a bridge network (for example a container bridge), or on a separate station in the same network topology and address space as the connector.

## Decision

An engine connection defaults to `127.0.0.1` and MAY point at any host whose addresses are all in an allowed range. Which network segment the host sits on does not matter; its address does.

| Allowed by default | Range |
|---|---|
| Loopback | `127.0.0.0/8`, `::1` |
| Private IPv4 (RFC 1918) | `10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16` |
| IPv6 unique local (RFC 4193) | `fc00::/7`, except the cloud metadata addresses below |

IPv4-mapped IPv6 addresses are judged as the IPv4 address they carry. **Everything else is refused by default**, including public addresses, link-local ranges (`169.254.0.0/16`, `fe80::/10`), zone-scoped addresses and shared address space (`100.64.0.0/10`).

### Opt-in

A connection MAY set `allowNonPrivateAddresses` to `true`. It is `false` when absent, and only the JSON boolean `true` turns it on. It then also allows other unicast addresses: public (for example a DMZ numbered with public addresses), link-local and shared address space.

- It belongs to one connection's own config. A plugin spec, a request, model output or another connection cannot set it, and each connection has its own sockets.
- The adapter warns at start for every connection that sets it.
- All the rules below still apply.

### Never allowed, with or without the opt-in

| What | Addresses |
|---|---|
| Cloud instance metadata, which hands out credentials | `169.254.169.254`, `169.254.170.2`, `169.254.170.23`, `169.254.0.23`, `100.100.100.200`, `168.63.129.16`, `192.0.0.192`, `fd00:ec2::/32`, `fd20:ce::254`, also when reached through the NAT64 prefix `64:ff9b::/96` |
| Not a single engine host | `0.0.0.0/8`, `::`, multicast, reserved `240.0.0.0/4` and broadcast |

The metadata list names the services known when this was written. It is not proof that a provider has no other; review it when adding a hosting target. The [case analysis](../security/cloud-metadata-address-analysis.md) gives each address's source and weighs unlocking them; David decided on 2026-11-26 that they stay locked with no override.

### Rules for every call to an engine

- The URL comes only from the connection's own config. Its scheme is `http` or `https`, with no user info, query or fragment.
- A host name is allowed. It is resolved when the connection is opened, **every** resolved address MUST be allowed, and the socket MUST connect to one of the addresses that were checked. This blocks DNS rebinding.
- Redirects MUST NOT be followed, and no HTTP proxy is used.
- A connection beyond loopback SHOULD use `https`. With plain `http`, prompts and answers cross the network unencrypted; the adapter warns at start.

### Plain http

Plain `http` is allowed only to the **local network** or in a **development environment**. Anywhere else needs `https`.

- The local network is loopback, the private ranges above and link-local (link-local still needs the opt-in to be reached at all). Shared address space and public addresses are not local.
- The environment comes from the process, never from a connection file or plugin spec: `DOTNET_ENVIRONMENT` for .NET and `NODE_ENV` for Node. Only the value `development` (any letter case) counts; unset or anything else is production.
- A development environment relaxes only this rule. It does not replace the opt-in and never reaches cloud metadata. The adapter warns when it relies on it.
- The rule applies to a literal address when the connection is read, and to every resolved address when the socket opens.

## Consequences

- The earlier rule "never a public address" becomes "never a public address unless the operator opts that connection in". With the opt-in, the connection config is what stands between the adapter and any host it names, so protect that file like other security settings. The engine receives prompts, and its replies remain untrusted input.
- `CLAUDE.md` and `.github/copilot-instructions.md` security rules, the protocol's SSRF rules and the threat model state this rule.
- Both stacks run the same cases from `testvectors/engine/address-policy.json`.
- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
