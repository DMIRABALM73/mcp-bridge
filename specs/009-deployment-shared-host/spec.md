# Feature spec: Deployment: shared-host site with in-process bridge (mode B)

Feature: `009-deployment-shared-host` · Status: Draft · Milestone: M3 (after spike) · Owner: David · Created: 2026-11-25
Bounded contexts: Channel, Operations (hosting) · Protocol: [mcpbridge-protocol-v0.3](../../docs/protocol/mcpbridge-protocol-v0.3.md) · Reference: [shared-host site + home LLM engine](../../docs/reference/host-llm-engine-client.md)

## Summary

The reference deployment: a Node 22 site on shared or managed hosting, where each plan is locked to one application stack such as PHP, Node.js or Python, runs the EMCPC and the bridge role in its own process, isolated in a worker thread that alone holds the keys, and accepts the home connector's WebSocket on its normal HTTPS port. Mode B is provisional until a 24 h spike passes; otherwise the same setup runs in mode A with a small VPS relay.

> **A reference, not a target:** the [reference deployment](../../docs/reference/host-llm-engine-client.md#reference-example) names one example shared-hosting provider. Every requirement here applies to any host with the same stack and limits.

## Clarifications

### Session 2026-11-25

- Q: Does gRPC work on a VPS (mode A relay)? → A: Yes. A dedicated VPS is deployed from an operating system or preset image of the owner's choice, with no port or protocol restriction, so gRPC runs normally there. The HTTP/1.1-only, WebSocket-only limitation applies only to shared/managed hosting plans (mode B), not to a VPS.
- Q: Does the .NET Core bridge NuGet package (for self-hosted ASP.NET Core API/Blazor apps) get its own feature spec, or fold into 009? → A: Folds into 009 — it is a second mode B case (alongside Node.js), not a separate feature.
- Q: Is mode B eligibility decided per hosting provider or per application stack? → A: Per stack, never per provider. Any provider is eligible on a stack with a published bridge build, and any provider is excluded otherwise. The host used for a spike is a test subject, not a special case.

## User stories

### US1 - Spike proves the host (P1)

Before building mode B, a spike runs the checks on the actual target host plan.

**Independent test:** Run the spike harness for 24 h and record each check.

**Acceptance scenarios**

1. Given the spike harness, when it runs 24 h with 15 s heartbeats, then the connection holds or reconnects in under 5 s.
2. Given any failed check, then the deployment is documented as mode A with a VPS relay.

### US2 - Bridge in a worker thread (P1)

The bridge runs in the site process but only its worker holds keys and session state.

**Independent test:** Load-test 16 sessions and measure event-loop delay of the site.

**Acceptance scenarios**

1. Given 16 sessions, then site event-loop delay stays under 50 ms.
2. Given site code, then it reaches the bridge only through the MCP transport interface and cannot read key files or the bridge DB.

### US3 - Fallback to mode A (P2)

If the spike fails, a small VPS runs the C# bridge and the site and home both dial out.

**Independent test:** Switch config to mode A and run the same acceptance tests.

**Acceptance scenarios**

1. Given mode A config, then nothing else in the site or home setup changes.

## Edge cases

- Shared host locks the plan to one application stack (PHP, Node.js, Python, …), decided at account setup: the regular case on shared hosting, not one provider's quirk. Mode B needs a bridge build for that exact stack; a host whose stack has no bridge build MUST fall back to mode A.
- .NET Core self-hosted stacks (an ASP.NET Core minimal API, Blazor Server, etc.) are a second mode B case: the existing C# bridge role (`McpBridge.Infrastructure` / `McpBridge.Application`) packaged as a NuGet package the host app references and runs in-process, the same role `@mcpbridge/bridge` plays for a Node.js site. **[ASSUMPTION]** No such package exists yet; until it ships, a .NET Core shared host also falls back to mode A.
- Host redeploy or restart: connector back within 30 s; queued jobs re-sent.
- Native modules blocked: pure-JS fallbacks.
- Proxy timeout on visitor requests: job pattern, never wait for the model.

## Functional requirements

| Id | Requirement |
|---|---|
| FR-009-01 | Mode B MUST be used only after the spike checks pass on the target plan. |
| FR-009-02 | The bridge role MAY run in the site's process, and then MUST run in a `worker_thread` that alone loads keys and session state. |
| FR-009-03 | The site MUST talk to the worker only through the MCP transport interface. |
| FR-009-04 | Keys, SQLite and logs MUST live outside `public_html`, readable only by the site account. |
| FR-009-05 | SQLite and logs MUST be encrypted at rest, or hold metadata only. |
| FR-009-06 | Site node certificates MUST be 7 days or less and renew automatically. |
| FR-009-07 | The WebSocket binding MUST be used on managed hosting; heartbeats MUST be 15 s. |
| FR-009-08 | Site dependencies MUST be audited in CI (`pnpm audit`). |
| FR-009-09 | Mode A with a VPS relay MUST work with only a config change. |
| FR-009-10 | A shared host whose application stack (PHP, Python, …) has no published bridge build MUST default to mode A with a VPS relay; mode B applies only to a stack with a bridge build (Node.js today, and a .NET Core NuGet package for a self-hosted ASP.NET Core app once it ships). |
| FR-009-11 | Mode B eligibility MUST be decided by the host's available application stack only, never by the specific hosting provider; any provider offering a stack with a published bridge build qualifies. The spike rule (FR-009-01) and the WebSocket rule (FR-009-07) apply to every provider. |

## Key entities

- **DeploymentConfig:** role, deployment id, binding, path, trust profile, key/storage/log paths, limits.
- **SpikeResult:** check, how, pass condition, observed, pass/fail.

## Success criteria

| Id | Measure |
|---|---|
| SC-009-01 | All spike checks pass, or mode A is chosen, before M3 starts. |
| SC-009-02 | Event-loop delay p99 under 50 ms at 16 sessions. |

## Open questions

- [ASSUMPTION] The target host's proxy timeout for visitor requests; measured by the spike.
- [ASSUMPTION] No .NET bridge NuGet package exists yet; until it ships, a .NET Core shared host falls back to mode A.

## Normative source (protocol v0.3, verbatim)

> Copied from `docs/protocol/mcpbridge-protocol-v0.3.md`. If they differ, the protocol doc wins and this copy must be refreshed.

#### Deployment modes

Pick the mode by which side can keep a reachable listener; the protocol, trust checks and end-to-end encryption are the same in all three.

| Mode | Listener needs | Fits | Watch out for |
|---|---|---|---|
| A. Relay | A public host with static DNS | Both ends on dynamic IPs or behind NAT | One more host to run and patch |
| B. External side | The external host accepts inbound HTTPS | Your example: an external client on a shared host that runs only Node.js | Shared hosts often allow only HTTP/1.1, so use the WebSocket binding |
| C. Local side | A reachable local address (port forward, static IP or dynamic DNS) | On-site servers with a fixed address, closest to classic OpenVPN | Opens an inbound port on the private network |

In mode B the Node build of EMCPC also carries the EMCPB listener and the minimum client functions (trust warnings, approvals), so a separate bridge host is not needed.

When the bridge role is co-located with an endpoint (modes B and C), the hop between them runs in-process but MUST keep every check: hop handshake, identity, approval and the E2E handshake. Code paths stay identical across modes, and the sequence under Session flows applies unchanged.

Mode B is allowed only when the shared host protects the session metadata it sees:

- The bridge role MAY run inside the site's own process, isolated in a worker thread that alone holds its keys; where the host allows, a separate background process with its own account is stronger.
- Metadata at rest (SQLite and log files) is encrypted, and admin views of it require operator login.
- Node ids and endpoint ids shown to the bridge can be opaque aliases, so the host learns which sessions exist but not what they are.
- If the host cannot meet these conditions, use mode A with a separate relay instead.

**Mode B is provisional until a spike passes on the actual target host.** Typical shared hosts do not let a Node app own an HTTP/2 port, so mode B is expected to be WebSocket-only, and some hosts cut idle WebSockets after 30–60 s. The spike runs a Node WebSocket listener with 15 s heartbeats for 24 hours and must show:

| Check | Pass when |
|---|---|
| Connection lifetime | Held 24 h with heartbeats, or reconnects in under 5 s when the host cuts it |
| Background process | The bridge runs as a process separate from the public web app, and survives host restarts |
| Secret storage | Private keys can be kept outside the web root, readable only by the service account |
| Encrypted storage | SQLite and log files can be encrypted at rest |
| Native modules | The chosen SQLite, compression and Noise packages load, or their pure-JS/WASM fallbacks work |

If any check fails, that host uses mode A instead. Keys on a shared host are an accepted residual risk, limited by certificates of 7 days or less.

