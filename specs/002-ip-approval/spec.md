# Feature spec: IP whitelist with operator approval

Feature: `002-ip-approval` · Status: Draft · Milestone: M1 · Owner: David · Created: 2026-11-25
Bounded contexts: Trust, Operations · Protocol: [mcpbridge-protocol-v0.3](../../docs/protocol/mcpbridge-protocol-v0.3.md)

## Summary

The third trust factor: after the handshake, a node asks to be whitelisted from its current address. A first-seen (node id, prefix) pair waits for an operator. Approvals last 30 days per prefix and renew with heartbeats. In mode A the relay host owner approves and the local side is untrusted until approved.

## Clarifications

### Session 2026-11-26

- Q: Approval expires while the connection is still open: continue until the next reconnect, or close at once? → A: Close at once. The connection drops the moment `approval_ttl_days` lapses, rather than waiting for a reconnect; the node then re-requests and re-enters the normal first-seen/approval flow.

## User stories

### US1 - First-seen prefix waits for approval (P1)

A home connector reconnects from a new IPv4 address; the bridge holds it in PENDING_APPROVAL and the operator approves it.

**Independent test:** Connect from a new address, approve with the CLI within 60 s, and check the connection goes Active and registration is released.

**Acceptance scenarios**

1. Given a node with no approval for 203.0.113.7/32, when it sends `WhitelistRequest`, then it gets `WHITELIST_STATUS_PENDING_APPROVAL` and a pending item appears for the operator.
2. Given a pending item, when an Approver approves it, then the waiting connection becomes Active and the approval expires in `approval_ttl_days`.
3. Given no decision within 60 s, then the connection closes with `IP_PENDING_APPROVAL`, the item stays pending, and the node retries every 30 s.

### US2 - Operator denies a prefix (P1)

An unexpected address is denied and stays denied.

**Independent test:** Deny a prefix and check the node is closed with `IP_DENIED` and does not retry from it.

**Acceptance scenarios**

1. Given a pending item, when the operator denies it, then the connection closes with `IP_DENIED` and later requests from that prefix are refused at once.

### US3 - Wider prefix for one node behind CGNAT (P2)

The home line rotates IPv4 inside a /24 or has an IPv6 /56; the operator approves the wider prefix for this node only.

**Independent test:** Approve a /56 for node X and check node Y from the same /56 still waits.

**Acceptance scenarios**

1. Given an approval of 2001:db8:abcd::/56 for node X, when node X connects from any address in it, then it is Active at once.
2. Given the same, when node Y connects from that /56, then it waits for approval.

### US4 - Approved prefixes renew and go idle (P3)

Heartbeats keep an approved prefix active; without heartbeats it leaves the active list but stays approved.

**Independent test:** Stop heartbeats for longer than `whitelist_ttl_seconds` and reconnect.

**Acceptance scenarios**

1. Given an Active prefix, when no heartbeat arrives for `whitelist_ttl_seconds`, then it leaves the active list and a reconnect from it is Active at once without a new approval.

## Edge cases

- More than 4 pending connections from one prefix: the fifth is closed at once with `IP_PENDING_APPROVAL` and not queued.
- 256 pending connections in total: new first-seen requests are closed and logged; existing items stay.
- The address the node claims differs from the observed address: the observed address (or a verified forwarded address from a configured proxy) wins; the claim is shown to the operator.
- IPv4-mapped IPv6 address (::ffff:a.b.c.d): normalised to IPv4 /32.
- Approval expires while connected: the connection MUST close at once, not continue until the next reconnect.

## Functional requirements

| Id | Requirement |
|---|---|
| FR-002-01 | After the hop handshake the peer MUST send `WhitelistRequest`; the listener MUST record the address it observes on the socket, or the proxy's verified forwarded address when configured. |
| FR-002-02 | Default prefixes MUST be IPv4 /32 and IPv6 /64; IPv4-mapped IPv6 MUST be normalised to IPv4. |
| FR-002-03 | A first-seen (node id, prefix) pair MUST enter PENDING_APPROVAL; the connection MAY wait up to 60 s and MUST then close, keeping the request for the operator. |
| FR-002-04 | There MUST be at most 4 pending connections per prefix and 256 in total. |
| FR-002-05 | An approval MUST last `approval_ttl_days` (default 30) for that node id and prefix. |
| FR-002-06 | An operator MAY approve a wider prefix for a single node id; it MUST NOT apply to other nodes. |
| FR-002-07 | Active entries MUST renew with heartbeats and leave the active list after `whitelist_ttl_seconds` without one, keeping their approval. |
| FR-002-08 | In mode A, an LMCPC's endpoint registrations MUST be held (`held_for_approval`) until it is approved, and no session can reach it. |
| FR-002-09 | Every request, pending, approval, denial, activation and expiry MUST be logged and every decision audited with the operator's signature. |
| FR-002-10 | Every EMCPC MUST show the PENDING_APPROVAL state, retry without losing the user's request, and, when it is the listener (mode B), offer approve and deny. |
| FR-002-11 | When an approval's `approval_ttl_days` lapses while its connection is still open, the connection MUST close at once; it MUST NOT wait for the next reconnect. |

## Key entities

- **IpPrefix:** family, network bytes, prefix length; normalised.
- **IpApproval:** node id, prefix, status (Pending, Approved, Denied, Expired), requested at, decided by, decided at, expires at, claimed address and reason.
- **ActiveEntry:** node id, prefix, active until (renewed by heartbeat).

## Success criteria

| Id | Measure |
|---|---|
| SC-002-01 | An approved node reconnecting from an approved prefix is Active in under 1 s after the handshake. |
| SC-002-02 | No more than 256 pending items ever exist; the 257th request is refused within 10 ms. |
| SC-002-03 | Every approval decision in the audit table has an operator id and signature. |

## Open questions about the pending limits (2026-11-30)

- [NEEDS CLARIFICATION] The protocol lists the limits on connections waiting for approval among the transport limits, which each side advertises and where the smaller value applies (FR-003-10). As written, a peer could advertise 1 and lower how many connections the other side lets wait. These limits protect the side that holds them. Should they be its own settings, as the limits on held certificate checks are (FR-001-21)? Nothing enforces either today.

## Normative source (protocol v0.3, verbatim)

> Copied from `docs/protocol/mcpbridge-protocol-v0.3.md`. If they differ, the protocol doc wins and this copy must be refreshed.

#### Factor 3: IP whitelist with operator approval

- After the handshake, the peer sends `WhitelistRequest`. The listener records the address it observes on the socket (or the proxy's verified forwarded address, when configured).
- A first-seen (node id, prefix) pair enters PENDING_APPROVAL. The connection MAY wait up to 60 s for a decision, then MUST close; the request itself is kept for the operator and the peer retries.
- Limits: at most 4 pending connections per prefix and 256 in total.
- In mode A the approver is the owner of the relay host, and a local side (LMCPC) is untrusted until approved: its endpoint registrations are held and no session can reach it.
- Approval lasts `approval_ttl_days` (default 30) for the prefix: IPv4 /32, IPv6 /64. Approved prefixes renew with heartbeats and leave the active list after `whitelist_ttl_seconds` without one, keeping their approval.


#### Minimum client functions on the External side

Every EMCPC, including the Node-only shared-host build, MUST:

1. Show trust warnings with fingerprint and reason, and apply the operator profile in force.
2. Show PENDING_APPROVAL state and retry without losing the user's request.
3. Offer approve and deny for incoming first-seen peers when it is the listener (mode B).
4. Show the per-session channel name and peer identity for each open session.
5. Keep the audit log described under Logging and storage.

