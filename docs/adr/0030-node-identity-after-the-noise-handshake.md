# ADR 0030: Nodes prove identity after the Noise handshake

Status: Accepted · Date: 2026-12-01 · Source: David, 2026-12-01 · Supersedes [ADR 0002](0002-noise-xx-for-hop-and-end-to-end-identity.md)

> [ADR 0032](0032-rsa-keys-have-size-and-exponent-limits.md) (accepted 2026-12-01) adds RSA key limits to step 2 of the order of checks and to the signature schemes.
> [ADR 0033](0033-ed25519-verification-without-the-cofactor.md) (accepted 2026-12-01) says what "verified strictly" means.

## Context

ADR 0002 puts each node's identity inside Noise messages 2 and 3, with signatures over the handshake hash. That cannot be built: a side would need the hash before the handshake ends, and as the contract defines it, the signature would cover itself ([analysis](../security/identity-signature-analysis.md)). Nothing implements it yet.

## Owner's rulings (2026-12-01)

1. Option B: identity is sent after the handshake. In the owner's words: "B, don't mix user Id verification with traffic authentication".
2. Asked how far that separation goes: to the new node design. ADR 0027 and ADR 0028 stay as accepted.
3. Each signature names the signer's role and the factor, and the certificate key and the API key must be different keys.
4. One signature scheme is fixed for each key type, Ed25519 is verified strictly, and low-order public keys are refused at enrolment.

How keys below the minimum policy prove possession is decided in [ADR 0031](0031-a-weak-key-is-held-only-if-its-proof-is-defined.md).

## Acceptance

On 2026-12-01 the owner accepted this record, with its empty handshake payloads, the eight signature labels and the 10 s and 70 s waits, which were proposed as assumptions. The limits that it says are missing, and its open question, stay open. Acceptance is not readiness to ship: see Consequences and Risks that remain. Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.

## Decision

Every hop and every bridged session still starts with `Noise_XX_25519_ChaChaPoly_SHA256`, as Noise revision 34 defines it. The payloads of its three messages are empty. TLS stays plumbing only.

### Identity messages

| Step | From | Message, as a Noise transport message |
|---|---|---|
| 1 | Responder | `IdentityPayload` |
| 2 | Initiator | `IdentityPayload`, sent only after step 1 has passed every check |
| 3 | Responder | Sent only after step 2 has passed every check: `HandshakeResult` on a hop, `SessionAccepted` end to end |

- On a hop the identity is `HopMessage.identity`; end to end it is `E2eMessage.identity`.
- Until both identities have passed, the stream is encrypted but **not authenticated**. Each side accepts only the message that comes next. Anything else closes the stream. No application data is sent.
- An identity message fits in one Noise transport message (at most 65 535 bytes), and its size is checked before it is parsed.
- Each wait has a limit: the initiator waits at most 10 s for the responder's identity, counted from sending message 3. The responder's wait for the initiator's identity, and the initiator's wait for step 3, are limited to 70 s, each counted from sending its own identity, so that the other side can hold a check for 60 s.

### What is signed

- Both signatures are over an ASCII label, with no terminator, followed by the 32 bytes of the **final** handshake hash.
- The label is `mcpbridge/v1/<hop|e2e>/<initiator|responder>/<cert|apikey>`: eight fixed values, none the start of another.
- The verifier builds the label from what it expects. It never takes any part of it from the peer.
- The API key and the certificate key are different keys. An API public key equal to the certificate's public key is refused when it is enrolled and when it is verified.

### Order of checks

1. Message size, decoding and protocol version.
2. The leaf certificate's key has a signature scheme (below, and ADR 0031). If not, the certificate is rejected.
3. The certificate signature verifies. **Until it does, nothing is held, counted, alerted, accepted or pinned.**
4. The certificate is rated, revocation included. REJECT closes; WARN holds.
5. The API key is found, differs from the certificate key, its signature verifies, and it is valid and has the scope.

### Signature schemes

The verifier takes the scheme from the public key that it has parsed. No field names an algorithm.

| Key | Signature |
|---|---|
| Ed25519 | Verified strictly. A low-order public key is refused, when enrolled and when verified |
| ECDSA P-256, P-384, P-521 | With SHA-256, SHA-384 and SHA-512. IEEE P1363 encoding, exactly 64, 96 or 132 bytes. High and low S are both accepted |
| RSA 3072 bits or more | RSASSA-PSS with SHA-256, MGF1 with SHA-256 and a 32-byte salt, set when signing and when verifying. PKCS#1 v1.5 is never accepted |

Because both S values are accepted, a second valid ECDSA signature can be made from a first without the key. Signature bytes are never used as an identifier or to detect a replay.

### Users are not part of node authentication

- An identity message carries no user token and no user claim.
- A user token is none of the three factors. It cannot replace, complete or rescue a node check, and no node's rating or acceptance depends on a user.
- ADR 0027 and ADR 0028 are unchanged. The optional user token of a local client, and the access token on the MCP side, belong to those edges. A user token never crosses the bridge (ADR 0028).

### What the signatures cover

They cover the label and the hash only. Features and limits travel in the identity message, encrypted and authenticated by Noise on a stream whose identity the signatures bind to that handshake. The earlier statement that features are "inside the signed handshake" was not accurate. The protocol also now names RSA among the signature types.

## Wire change

`IdentityPayload` keeps its fields and numbers. `HopMessage` gains `identity = 15` and `E2eMessage` gains `identity = 6`, both from reserved ranges. The analysis said that field numbers need not change; it did not count these two new fields. The change is not compatible with the old exchange. Nothing implements either.

`buf breaking` reports both, because each takes a number out of a reserved range. Neither number was ever used by a field, and `proto/CLAUDE.md` says that new fields go in those ranges. This record is the reason that Constitution XV and `proto/CLAUDE.md` ask for before MVP.

## Options not chosen

| Option | Reason |
|---|---|
| A: pause in the middle of the handshake to sign | It reads the handshake hash before the handshake ends, against section 5.2 of the Noise specification, needs an exception to "exactly as defined" and changes to both copied libraries. No attack on it is known |
| C: sign the Noise static key | The signature stays valid as long as that key does, so it is not tied to a session |

## Consequences

- An initiator gets the acceptance after three round trips instead of two, on the hop and again on each session. This is counted from the message flow, not measured. It uses part of the 20 ms LAN budget that SC-001-02 assumes.
- Neither handshake library needs a change for this. A wrapper gives out the hash only after the handshake has ended.
- Vectors in `testvectors/noise/` do not exist yet (T001-005). They must hold the signed input bytes, and accept and reject cases for each scheme. Interoperability is shown only when each stack verifies what the other signs.
- Constitution 2.12.0, the protocol, the `.proto` file and specs 001 and 004 say the same.
- The work that the analysis blocked can start. Signing and verification code also needs the largest accepted RSA key and exponent to be decided (spec 001, Open questions).

## Risks that remain

- This design has had no formal analysis and no external review. The review that the protocol requires before 1.0 must include it.
- Anyone who reaches a listener can start handshakes, receive the responder's certificate and API key id, and keep a stream waiting for up to 70 s. The responder's identity was already sent to an unknown initiator in ADR 0002. **How many such streams a listener holds is not limited yet** (spec 001, Open questions).
- A signature is verified, with a key that the unproven peer chose, before the certificate is rated. That is what keeps a copied certificate from raising alerts. **No largest RSA key or public exponent is set**, so a very large one could make each check costly. Not measured (spec 001, Open questions).

## Open questions

- Should a verifier also refuse a peer that presents the verifier's own certificate or API key? The analysis proposed it beside the role label. The role label alone stops a reflected signature, and roles that share a node (modes B and C) might share a credential. The owner was not asked.
