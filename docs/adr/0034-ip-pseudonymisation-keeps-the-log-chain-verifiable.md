# ADR 0034: IP pseudonymisation keeps the log chain verifiable

Status: Accepted · Date: 2026-12-02 · Source: rules audit, 2026-12-02; accepted by David, 2026-12-02

> This record narrows [ADR 0008](0008-logging-all-events-daily-5-mb-files-sqlite-long-term.md): its 30-day IP pseudonymisation stays, and this record says how it is done. It reopens nothing else in that record.

## Acceptance

On 2026-12-02 the owner accepted this record, rules 5 and 6 included, which were proposed as assumptions. The three open questions stay open, and rules 5 and 6 stand as written until they are answered. The drafts in spec 007, its plan and tasks and the protocol are settled. The edge case in spec 007 about losing the key of `ip_ref` stays an assumption, since this record does not decide it. Acceptance is not readiness to ship: nothing is built. Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.

## Context

Three rules, each sound alone, defeat one another when chained.

1. **Integrity (Constitution IV, VIII).** Events are tamper-evident: each line carries `prev_hash`, an HMAC of the previous line, and every human decision records a signed audit entry (protocol, Logging and storage).
2. **Content (protocol, Daily log files).** Each line holds `ip` as written, so the HMAC covers the IP.
3. **Privacy (ADR 0008, FR-007-07).** After 30 days the database replaces each IP with a keyed hash. Rows stay for 365 days. Log files are deleted after 14 days.

Taken together: once a row's IP is replaced, the row no longer reproduces the line the HMAC was made over, and the files that could prove it are gone. `audit_chain` keeps only the last `prev_hash` of each day. For days 30 to 365 the chain cannot be verified, so the tamper-evidence of rule 1 holds for 30 days of the 365 that rule 3 keeps. Rule 3, a privacy measure, has switched off rule 1.

A second gap sits beside it. The protocol does not say whether pseudonymisation reaches `ip_approvals`. If it did, the third factor of Constitution II (operator approval of the peer's current IP prefix) could no longer be shown to the operator or compared with what the peer presents.

The protocol already solved the same shape once: payload content is kept apart from the chained line, which holds only a keyed hash of it, so that erasing the content leaves the chain whole.

## Decision

Apply the same pattern to IP addresses.

1. **The chain covers a commitment, not the clear address.** Each line carries `ip_ref`, a keyed hash of the address (HMAC-SHA-256, key from the OS secret store, separate from the chain key). `prev_hash` covers `ip_ref`.
2. **The clear address lives beside the line, not in the chained text.** It is stored in its own field and column, outside the bytes the HMAC covers. Within 30 days anyone holding the key can check that it matches `ip_ref`.
3. **At 30 days the clear address is erased** from the database. `ip_ref` stays. Chain verification no longer needs the clear address, so it holds for the whole 365 days.
4. **Daily log files** hold the clear address for their 14 days, as now.
5. **`ip_approvals` is not pseudonymised while an approval is active or pending.** The prefix is the thing approved, and the operator and the connection check need it. After an approval expires or is revoked, its prefix follows rule 3 (30 days, then erased).
6. **Signed decisions name the prefix through `ip_ref` and the prefix length.** A signature is therefore not broken when the clear prefix is erased. While the approval is active, the clear prefix is in `ip_approvals`.

## Effect on the rules it touches

| Rule | After this record |
|---|---|
| Constitution IV, VIII (tamper-evident, signed) | Holds for the whole retention, not 30 days of it |
| ADR 0008 (pseudonymise after 30 days) | Unchanged in effect: the clear address is gone at 30 days |
| Constitution II, factor 3 | Not affected: active approvals keep the clear prefix |
| Constitution VIII (never leak) | The key behind `ip_ref` is a secret and never goes to SQLite or logs |

## Options not chosen

| Option | Reason |
|---|---|
| Recompute the chain after pseudonymising | It would rewrite history, which is what the chain exists to prevent |
| Keep clear IPs for 365 days | It drops the privacy measure the owner accepted in ADR 0008 |
| Store a per-row line hash and check only the links | Detects removal and reordering, not an edit to a field. Weaker than the commitment above |
| Leave the order of rules as it is | Each rule is right alone; the failure is in the chain between them, which order does not change |

## Consequences

- Spec 007 (FR-007-02, 03, 07, new FR-007-12 to 14, its copy of the protocol, plan and tasks T007-015 to 020) and the protocol's Logging and storage section already say so. Tasks T007-015 to 020 can start.
- Spec 002 owns `IpApproval` and needs a requirement that points to FR-007-14. It is not drafted.
- The log line gains a field, `ip_ref`. That is a wire-of-the-log change and ships with a vector (Constitution VII).
- A test at both sides of the boundary: at 29 days the clear IP is present and matches `ip_ref`; at 31 days it is erased and the chain still verifies.
- A second test: edit one non-IP field of a row older than 30 days; chain verification reports it.
- A third: pseudonymisation leaves an active `ip_approvals` row intact.
- A new secret (the `ip_ref` key) needs its place in the secret store and a note in the logging security notice.

## Open questions

- Is rule 5 right for revoked approvals, or should the clear prefix be erased at once on revocation?
- Should rule 6 sign the clear prefix instead, and accept that an expired decision cannot be re-verified after the erasure?
- Does `ip_ref` need a rotation policy for its key, and what happens to old references when it rotates?

## Not verified

Nothing is built. The reading of the protocol (that `ip` is inside the chained text, and that pseudonymisation reaches only `events`) comes from the protocol text and spec 007, not from code. Whether the log importer already treats the field differently is not checked.
