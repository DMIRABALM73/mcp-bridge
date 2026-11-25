# Feature spec: Deployment: Hostinger site with in-process bridge (mode B)

Feature: `009-deployment-hostinger` · Status: Draft · Milestone: M3 (after spike) · Owner: David · Created: 2026-11-25
Bounded contexts: Channel, Operations (hosting) · Protocol: [mcpbridge-protocol-v0.3](../../docs/protocol/mcpbridge-protocol-v0.3.md) · Reference: [Hostinger + Ollama](../../docs/reference/hostinger-ollama.md)

## Summary

The reference deployment: a Node 22 site on Hostinger managed hosting runs the EMCPC and the bridge role in its own process, isolated in a worker thread that alone holds the keys, and accepts the home connector's WebSocket on its normal HTTPS port. Mode B is provisional until a 24 h spike passes; otherwise the same setup runs in mode A with a small VPS relay.

## User stories

### US1 - Spike proves the host (P1)

Before building mode B, a spike runs the checks on the actual Hostinger plan.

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

- Hostinger redeploy: connector back within 30 s; queued jobs re-sent.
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
| FR-009-08 | Site dependencies MUST be audited in CI (`npm audit`). |
| FR-009-09 | Mode A with a VPS relay MUST work with only a config change. |

## Key entities

- **DeploymentConfig:** role, deployment id, binding, path, trust profile, key/storage/log paths, limits.
- **SpikeResult:** check, how, pass condition, observed, pass/fail.

## Success criteria

| Id | Measure |
|---|---|
| SC-009-01 | All spike checks pass, or mode A is chosen, before M3 starts. |
| SC-009-02 | Event-loop delay p99 under 50 ms at 16 sessions. |

## Open questions

- [ASSUMPTION] Exact Hostinger proxy timeout for visitor requests.
- [ASSUMPTION] Whether gRPC works on a Hostinger VPS plan (not needed for managed hosting).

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

Mode B is allowed only when the shared host protects the session metadata it sees. **[ASSUMPTION]** My reading of "view secured or process on backlevel":

- The bridge role MAY run inside the site's own process (David's preference on managed hosting), isolated in a worker thread that alone holds its keys; where the host allows, a separate background process with its own account is stronger.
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

