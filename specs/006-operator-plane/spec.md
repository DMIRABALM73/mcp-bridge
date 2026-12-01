# Feature spec: Operator plane and management surfaces

Feature: `006-operator-plane` · Status: Draft · Milestone: M1 (CLI), M4 (web UI, MFA) · Owner: David · Created: 2026-11-25
Bounded contexts: Operations, Trust · Protocol: [mcpbridge-protocol-v0.3](../../docs/protocol/mcpbridge-protocol-v0.3.md)

## Summary

Every human decision goes through one Admin interface that is never exposed by default, needs MFA and writes a signed audit entry. The external side (for example a site on shared hosting) gets a `BridgeAdmin` TypeScript command API; the local side gets a minimal web UI on 127.0.0.1 plus a matching CLI. Both are clients of the same Admin service.

## Clarifications

### Session 2026-11-30

- Q: Should the Development profile allow one-click acceptance of a weak key? → A: No. A weak key always needs the fingerprint (FR-006-07, FR-001-06). Other warnings keep the Development behaviour.
- Q: May the local UI also listen on IPv6? (change guide D-8) → A: Yes, only from the same machine. Reason given: IPv6 is needed for local IoT cases, where a client runs on a small single-board computer. Loopback serves a client on that same computer only; a client on another device is covered in spec 005. FR-006-10 and the protocol's management surface text now name both loopback addresses ([ADR 0020](../../docs/adr/0020-local-ui-on-ipv4-and-ipv6-loopback.md)). The Admin service listener (FR-006-01) was not part of the question and is unchanged.

## User stories

### US1 - Operator approves from the CLI (P1)

On a headless home machine or relay the operator lists and decides pending items from the CLI.

**Independent test:** Create a pending IP item and a WARN certificate, decide both from `mcpbridge` and check the audit table.

**Acceptance scenarios**

1. Given pending items, when `mcpbridge approvals list` runs, then each shows kind, node id, prefix or fingerprint, reasons and first seen.
2. Given `mcpbridge approvals approve <id> --prefix-len 56`, when the operator is an Approver in the admin OS group, then the decision is recorded and signed.

### US2 - Site admin manages the bridge from TypeScript (P1)

Site admin pages and workflows call `BridgeAdmin` to handle approvals, trust warnings, API keys, nodes, sessions, fallback and audit.

**Independent test:** Call each command with Auditor, Approver and Admin assertions and check the role matrix.

**Acceptance scenarios**

1. Given an Auditor assertion, when `admin.keys.issue` is called, then it fails with `UNAUTHENTICATED`/permission error and nothing is issued.
2. Given an Admin, when `admin.keys.issue` runs, then the private key is returned once and only the public key is stored.
3. Given an `approvalPending` event, when it fires, then the site can notify its admins.

### US3 - Home user manages the connector in a browser (P2)

The person running the home machine opens http://127.0.0.1:8765 and sees Status, Approvals, Keys and certificates, Endpoints and models, Logs, Settings.

**Independent test:** Open the UI from the same host and from another host; only the same host works.

**Acceptance scenarios**

1. Given a request from another host, then the UI is unreachable (bound to loopback or a Unix socket).
2. Given a valid local password plus TOTP, when the user signs in, then screens load and every action calls the local Admin service.

### US4 - MFA and roles (P2)

Operators sign in with WebAuthn or TOTP and act within their role.

**Independent test:** Try each action with each role.

**Acceptance scenarios**

1. Given an Approver, when they issue a key, then it is refused.
2. Given any decision, then the audit entry holds who, what, when, from where and the operator's signature.

### US5 - Trust-warning profiles (P2)

Production requires a typed fingerprint; Development allows a click but warns on every start. A weak key needs the fingerprint in both.

**Independent test:** Switch profiles and accept a WARN certificate each way.

**Acceptance scenarios**

1. Given Development, when the node starts, then a warning is logged that the development profile is on.
2. Given Development and a WARN certificate whose key meets the policy, when the operator accepts with a click, then it is accepted.
3. Given Development and a key below the policy, when an acceptance arrives without the fingerprint or with a wrong one, from the CLI, the UI or `BridgeAdmin`, then the Admin service refuses it.
4. Given Development and a key below the policy, when the correct fingerprint is entered or scanned, then that held check is accepted.

## Edge cases

- Admin listener misconfigured to 0.0.0.0: refuse to start unless remote admin is enabled with the Noise hop handshake and an `admin`-scoped key.
- Operator signing key missing: decisions refused, not recorded unsigned.
- Two operators decide the same item: first decision wins; second gets a conflict.
- Lost TOTP device: recovery by an Admin on the local CLI with OS admin group membership. [ASSUMPTION]

## Functional requirements

| Id | Requirement |
|---|---|
| FR-006-01 | The Admin gRPC service MUST listen on a separate listener bound to a Unix socket, named pipe or 127.0.0.1 by default. |
| FR-006-02 | Remote administration MAY be enabled only over the Noise hop handshake with an operator certificate and an API key with the `admin` scope. |
| FR-006-03 | The CLI, the EMCPC client UI, the `BridgeAdmin` TypeScript API and the local web UI MUST all be clients of the Admin service; there MUST be no second way in. |
| FR-006-04 | Roles MUST be Approver, Auditor and Admin with the permissions in the roles table. |
| FR-006-05 | Operators MUST sign in with MFA (WebAuthn preferred, or TOTP); the local CLI MUST also require the OS account to be in the service's admin group. |
| FR-006-06 | Each decision MUST be signed with the operator's key and stored in the audit table and the log chain with who, what, when and from where. |
| FR-006-07 | Under the Production profile, accepting a WARN certificate MUST require the typed or scanned fingerprint; Development MUST log a warning on every start. In every profile, accepting a certificate with a key below the minimum policy MUST require the fingerprint, and the Admin service MUST refuse any other acceptance. |
| FR-006-08 | `BridgeAdmin` MUST offer approvals (list, approve with prefix length, deny), trust (accept with typed fingerprint, reject), keys (list, issue, revoke), nodes (revoke), endpoints (list), sessions (list, close), fallback (set), audit (query), and events `approvalPending`, `trustWarning`, `endpointOffline`. |
| FR-006-09 | Every `BridgeAdmin` call without a valid operator and MFA assertion MUST fail with `UNAUTHENTICATED`. |
| FR-006-10 | The local UI MUST be served only on loopback, at port 8765 on 127.0.0.1 and, where the host has IPv6, on ::1 (or a Unix socket). It MUST keep working on a host without IPv6 and MUST NOT answer on any other address. It has screens Status, Approvals, Keys and certificates, Endpoints and models, Logs, Settings, and login by local password plus TOTP. |
| FR-006-11 | The CLI MUST offer the same actions as the UI (`mcpbridge approvals list`, `mcpbridge keys rotate`, ...). |
| FR-006-12 | Allowed origins, authorization servers and identity providers, local clients, user grants, approvals for unproven local callers and for mirrored headers, and the hosting proxy choice MUST be listed, added, changed and removed only through the Admin interface, each change as a signed decision with sign-in with a second factor and a role. The management UI MUST be able to edit them. |
| FR-006-13 | Every Admin and management UI request that reads or changes anything MUST require a signed-in operator with a role that allows it. Without a credential, only what performs nothing and is needed to sign in MUST be answered. |

## Key entities

- **Operator:** id, display name, role, MFA method, public signing key, admin group membership (local).
- **AuditEntry:** id, at, operator, action, target, from (address or local), detail, signature, previous hash.
- **PendingItem:** IP prefix or certificate fingerprint awaiting a decision (owned by Trust).
- **TrustProfile:** Production or Development.

## Success criteria

| Id | Measure |
|---|---|
| SC-006-01 | 100% of decisions in the audit table verify against the operator's public key. |
| SC-006-02 | No admin endpoint answers on a non-loopback interface in a default install (port scan test). |
| SC-006-03 | Every `BridgeAdmin` command is covered by a role-matrix test. |

## Open questions

- [ASSUMPTION] Local UI port 8765 and password + TOTP login, to confirm.
- [ASSUMPTION] Whether Status and Approvals screens move into M1 (asked 2026-11-25).

## Normative source (protocol v0.3, verbatim)

> Copied from `docs/protocol/mcpbridge-protocol-v0.3.md`. If they differ, the protocol doc wins and this copy must be refreshed.

### Operator plane

Every human decision (approving an address, accepting a trust warning, issuing or revoking keys) goes through one admin interface that is never exposed by default, requires MFA, and records a signed audit entry.

#### Admin interface

- `Admin` gRPC service on a separate listener, bound to a Unix socket, named pipe or `127.0.0.1` by default.
- Remote administration MAY be enabled only over the same Noise hop handshake, with an operator certificate and an API key carrying the `admin` scope.
- The CLI and the EMCPC client UI are both clients of this interface; there is no second way in.

#### Operators and roles

| Role | Can |
|---|---|
| Approver | Approve or deny IP prefixes and trust warnings |
| Auditor | Read logs, audit entries and session metadata |
| Admin | Everything above, plus issue and revoke API keys, register endpoints, change config and add operators |

- Operators sign in with MFA: WebAuthn (preferred) or TOTP. The local CLI also requires the OS account to be in the service's admin group.
- Each decision is signed with the operator's own key and stored in the audit table and the log chain, with who, what, when and from where.

#### Trust-warning profiles

| Profile | Accepting a WARN certificate |
|---|---|
| Production (default) | The operator MUST enter or scan the peer's fingerprint obtained out of band; a click alone is refused |
| Development | A click is enough, except for a key below the minimum key policy; the node logs a warning on every start while this profile is on |

A key below the minimum key policy MUST be accepted only with the fingerprint, entered or scanned as under the Production profile, whatever the profile. The `Admin` service MUST refuse any other acceptance.

Every acceptance stores a pin and is logged at warning level.

#### Management surfaces

Both surfaces are clients of the same `Admin` service, so every rule above (roles, MFA, signed audit, fingerprint check) applies to both.

| Side | Surface | Used by |
|---|---|---|
| External (EC/EMCPC, e.g. a site on shared hosting) | TypeScript command API in the client module, called from the site's own admin pages, scripts or workflows | Site developers and site admins |
| Local (LMCPC/LC) | Minimal web UI served by the connector on loopback only (`127.0.0.1` and `::1`), plus the same actions as CLI commands | The person running the home machine |

##### External side: TypeScript commands

```ts
import { BridgeAdmin } from "@mcpbridge/emcpc/admin";

// The site's own admin login supplies the operator and an MFA assertion.
const admin = await BridgeAdmin.open({ operator: session.operatorId, mfa: session.mfaAssertion });

// Connection approvals (IP prefixes) and trust warnings
await admin.approvals.list();                                   // pending prefixes and certificates
await admin.approvals.approve(id, { prefixLen: 56 });            // optional wider prefix for this node only
await admin.approvals.deny(id);
await admin.trust.accept(id, { typedFingerprint });             // production profile requires it
await admin.trust.reject(id);

// API keys and nodes
await admin.keys.list();
const k = await admin.keys.issue({ nodeId, scopes: ["connect", "publish", "subscribe"], validDays: 90 });
await admin.keys.revoke(keyId);
await admin.nodes.revoke(nodeId);                               // ends all its sessions

// Endpoints, sessions, fallback, audit
await admin.endpoints.list();                                   // online / offline per alias
await admin.sessions.list();
await admin.sessions.close(sessionAlias);
await admin.fallback.set("llm-main", { enabled: true, kind: "openai-compatible", baseUrl, apiKeyEnv: "CLOUD_LLM_KEY" });
await admin.audit.query({ since, events: ["approval", "key"] });

// Notifications for the site's admin UI
admin.on("approvalPending", notifyAdmins);
admin.on("trustWarning", notifyAdmins);
admin.on("endpointOffline", markEndpointOffline);
```

- Issuing a key returns the private key once, for transfer to the node; the bridge keeps only the public key.
- Read calls need the Auditor role; approvals need Approver; keys, nodes and fallback need Admin.
- Without a valid operator and MFA assertion every call fails with `UNAUTHENTICATED`, so site code that is not an admin page cannot manage the bridge.

##### Local side: minimal UI

Served by the connector on loopback only, at port 8765 on `127.0.0.1` and `::1` (or a Unix socket), never on the network; reaching it remotely means an SSH tunnel or the operator's own VPN. Login is a local operator password plus TOTP.

| Screen | Shows and does |
|---|---|
| Status | Connection state (from the state machine), bridge identity and channel names, endpoint online or offline, model load |
| Approvals | Trust warnings for the bridge or site certificate, with fingerprint entry; pending items the other side reported |
| Keys and certificates | This node's API keys and certificate, renewal dates, rotate now; the private CA when the home side runs it |
| Endpoints and models | Allowed models, tools, `maxConcurrent`, `maxQueue`, context and output caps, engine health |
| Logs | Filter the daily logs and SQLite events by time, session and event type; export |
| Settings | Bridge URL, limits, log retention, trust profile |

- Built as a small static page bundled with the connector: ASP.NET Core minimal API for the C# connector, Fastify for the Node connector.
- Every screen action calls the local `Admin` service; the CLI offers the same actions (`mcpbridge approvals list`, `mcpbridge keys rotate`, and so on) for headless machines.
- The UI is part of milestone M1 as CLI only and gains the web screens in M4, per the milestone plan; Status and Approvals screens can move into M1 if you want them earlier.

