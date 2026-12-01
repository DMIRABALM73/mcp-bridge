# Contract: the weak key warning

Feature: [001](../spec.md) · Requirements: FR-001-17 to FR-001-22 · Used by every surface that shows the warning, in both stacks.

## Order of the alert

The first two lines give the severity and the **main reason, naming the type of weakness**. A weak key is always the main reason, whatever else is wrong with the certificate. A certificate that meets a REJECT condition is closed, and shows no warning.

```text
SECURITY RISK: {headline}
Main reason: {weakness type}

  Applies to:   {what is on hold}
  Found:        {key found}
  Required:     RSA 3072 bits or more; ECDSA P-256, P-384 or P-521; or Ed25519

  Node:         {node id}
  Fingerprint:  {fingerprint presented by this peer}
  Other issues: {other reasons, or "none"}

Risk:   {risk}
Action: Replace the certificate with one that meets the requirement. (Recommended)

On hold: this check ends in {seconds} s if you do not decide.
Accepting covers only what is on hold above. Every other check, including each session, is held on its own.
```

`{what is on hold}` is one of:

- `node connection`
- `session {session alias} to endpoint {endpoint label}, hop check`
- `session {session alias} to endpoint {endpoint label}, end-to-end check`

The session alias identifies the session: the `EMCH-` channel name comes from the finished handshake and may not exist yet while a check is held.

## Weakness types

| Type | When | `{headline}` | `{weakness type}` | `{key found}` | `{risk}` |
|---|---|---|---|---|---|
| `rsa-too-short` | RSA below 3072 bits | WEAK CERTIFICATE KEY | RSA key too short | RSA, {bits} bits | A key this short is easier to break than the policy allows. Whoever breaks it can pass this node's certificate check. |
| `curve-too-weak` | An elliptic curve weaker than P-256 | WEAK CERTIFICATE KEY | Elliptic curve too weak | ECDSA, {curve name} | A curve this small is easier to break than the policy allows. Whoever breaks it can pass this node's certificate check. |
| `type-not-allowed` | Any other key type that is not on the required list | CERTIFICATE KEY NOT ALLOWED | Key type not allowed by the policy | {algorithm name}, {size or curve name} | The policy does not accept this key type, so its protection has not been approved for this use. |

The third type does not call the key weak, because its strength may be unknown. The certificate check is one of three checks on a node (Constitution II); the text claims no more than that.

## Decision

- **Reject comes first and is the safe choice.** No option is preselected, and Enter alone accepts nothing.
- **In every profile, Development included,** accepting needs the fingerprint typed or scanned from the certificate's owner, for all three weakness types. No click accepts it. Beside the shown fingerprint, the alert says:
  `Do not copy this value. Type the fingerprint you got from the certificate's owner.`
- Nothing offers to remember the decision or to hide the warning.
- Each held check is decided on its own. No "accept all" action exists.
- When checks were refused because too many were on hold, the surface says: `{count} checks refused: too many on hold. None was accepted.`
- If the held check has already ended, the surface says: `Too late: this check has ended. Nothing was accepted.`

## Example

```text
SECURITY RISK: WEAK CERTIFICATE KEY
Main reason: RSA key too short

  Applies to:   session s-7f2a to endpoint Home LLM engine, end-to-end check
  Found:        RSA, 2048 bits
  Required:     RSA 3072 bits or more; ECDSA P-256, P-384 or P-521; or Ed25519

  Node:         mcpbridge://site-example/node/home
  Fingerprint:  3F2A 91C4 …  (example, shortened)
                Do not copy this value. Type the fingerprint you got from the certificate's owner.
  Other issues: self-signed

Risk:   A key this short is easier to break than the policy allows. Whoever breaks it can pass this node's certificate check.
Action: Replace the certificate with one that meets the requirement. (Recommended)

On hold: this check ends in 60 s if you do not decide.
Accepting covers only what is on hold above. Every other check, including each session, is held on its own.
```

## Data the alert needs

| Value | Carried by a pending item today? |
|---|---|
| Weak key reason | Yes (`TRUST_REASON_WEAK_KEY`) |
| Fingerprint, node id, other reasons | Yes |
| Key algorithm, size in bits or curve name, and weakness type | **No.** The wire message needs new fields (T001-034) |
| What is on hold: connection or session alias and endpoint, hop or end-to-end | **No.** Same task |
| Time left on the hold | **No.** Same task |

Logs and the signed audit entry record the weakness type, algorithm and size or curve. They hold no key material.
