# Analysis: can identity signatures be built as specified?

**Date:** 2026-11-30 · **Status:** decided by the owner on 2026-12-01 ([list](#decisions-needed)); the records, [ADR 0030](../adr/0030-node-identity-after-the-noise-handshake.md) and [ADR 0031](../adr/0031-a-weak-key-is-held-only-if-its-proof-is-defined.md), are accepted · This repeats and corrects an earlier analysis of the same day.

The text below describes the documents **as they were before the decisions**.

## Answer

**No. The way identity is proven cannot be built as written.** This affects factor 1 (certificate) and factor 2 (API key) of Constitution II, on every hop and every session.

- The [identity payload contract](../../specs/001-trust-handshake/contracts/identity-payload.md) asks each side to sign a value that already contains the signature. That is impossible.
- Any version of "sign the handshake hash inside message 2 or 3" needs a hash before the handshake ends. The protocol also requires Noise exactly as revision 34 defines it, and revision 34 says the handshake hash should only be read after the end.
- **Nothing running is exposed.** Neither stack has code of its own that runs the handshake for a connection, or that makes or checks an identity signature. The bridge's `Control` and `Session` calls answer "not implemented". This is a design gap, found before it was built.
- **Recommendation: option B.** Finish the handshake, then send the identities as the first encrypted messages, each signing the final handshake hash. It costs one extra round trip for each handshake.
- Eight more findings apply to the signature design. Settle them before T001-005 to T001-008.

| Id | Finding | Severity (our judgement) |
|---|---|---|
| [F-1](#f-1-proof-of-possession-must-come-before-any-trust-action) | The contract's check order rates the certificate before the peer has proven it holds the key | Medium |
| [F-2](#f-2-the-certificate-and-api-key-factors-can-collapse-into-one) | Both signatures sign the same bytes, and one key may serve as both factors | Medium |
| [F-3](#f-3-the-signed-input-must-name-the-signers-role) | Under option B, a peer could send the other side's signatures back as its own | High if built without a fix |
| [F-4](#f-4-one-library-default-accepts-a-signature-made-with-no-private-key) | `@noble/curves` by default accepts an Ed25519 signature made with no private key, if a low-order public key was enrolled | Medium |
| [F-5](#f-5-no-signature-scheme-is-fixed-and-library-defaults-do-not-interoperate) | No signature scheme is fixed, and the two stacks' defaults do not interoperate | Blocks interop; invites loosening checks |
| [F-6](#f-6-keys-that-may-be-accepted-have-no-way-to-prove-possession) | Keys an operator may accept have no defined way to prove possession; two rules conflict | Medium |
| [F-7](#f-7-the-protocol-text-leaves-out-rsa) | The protocol says "Ed25519 or ECDSA" signatures but allows RSA certificates | Low |
| [F-8](#f-8-features-are-not-covered-by-the-identity-signatures) | "Features are inside the signed handshake" is not accurate | Low (wording) |

## Corrections to the earlier analysis

1. **I recommended option A** (pause in the middle of the handshake to sign). **I withdraw that.** It reads the handshake hash before the handshake ends, against section 5.2 of the Noise specification, while the protocol requires Noise "exactly as defined".
2. **I said the receiver has the same problem as the signer. That was wrong.** The receiver can compute the value from the bytes it received. Only the signer cannot, because the value depends on what it is about to send. The libraries simply do not hand the value to either side early.

## The contradiction

Each rule below is reasonable alone. Together they cannot all hold.

| | Rule | Where |
|---|---|---|
| R1 | The handshake is Noise XX "exactly as defined in the Noise Protocol Framework, revision 34". | Protocol, Handshake |
| R2 | Messages 2 and 3 carry the identity, with signatures "over the Noise handshake hash". | Protocol, Handshake; [ADR 0002](../adr/0002-noise-xx-for-hop-and-end-to-end-identity.md); FR-001-02 |
| R3 | So a signer needs a handshake hash before the handshake has ended. | Follows from R2 |
| not R3 | `GetHandshakeHash()`: "This function should only be called at the end of a handshake, i.e. after the Split() function has been called." | [Noise rev 34](https://noiseprotocol.org/noise.html), section 5.2, which R1 adopts |

Section 11.2 describes the intended use for signatures: finish the handshake, then "sign the handshake hash" to get a token that "can't be used by the receiving party with a different sesssion" (spelling as published). Section 5.2 says "should", not "must".

The conflict can be settled two ways: a bounded exception to R1 (option A), or moving the identity so that R3 no longer follows (option B).

### Why the contract's definition cannot work

The contract says `handshake_hash` is "Noise h after message 2 (responder) or message 3 (initiator)". Writing a message ends by encrypting the payload and mixing the **ciphertext** into `h`. So `h` after message 2 depends on the encrypted payload, the payload contains the signature, and the signature would have to be made over `h`.

The contract's own assumption, "the Noise `h` value current when it writes its payload", is a different and possible value: `h` after the message's key tokens and before the payload. No library here offers it to the signer.

### What the libraries expose

| Library | What it exposes |
|---|---|
| C# (vendored) | No hash with message 1 or 2. The hash is returned only with message 3, after its payload is already encrypted ([HandshakeState.cs:291-301](../../src/dotnet/vendor/Noise/HandshakeState.cs#L291-L301)). |
| Node (vendored) | A `handshakeHash` getter that returns the running value at any time. `writeMessage` takes the finished payload and does the tokens and the payload in one call, so the signer cannot read the value in between. The getter's comment says it is undefined before message 3; that is not what the code does ([handshake-state.ts:60-63](../../src/node/vendor/noise/src/handshake-state.ts#L60-L63)). |
| Planned wrapper | [INoiseHandshake](../../src/dotnet/McpBridge.Infrastructure/Crypto/Noise/INoiseHandshake.cs) offers `HandshakeHash` and `WriteMessage(payload)`. It cannot be built as designed over either library. |

### The handshake hash is public

A probe rebuilt the final handshake hash from the three messages as sent, using SHA-256 and the protocol name only, with no key. It matched the library in 200 of 200 handshakes.

This does not weaken signing it. A channel binding value does not need to be secret: the signature needs the private key, it fits one handshake only, and it travels encrypted. It does mean that **knowing the hash proves nothing**. The channel name (FR-004-04), which comes from the hash, can be computed by the bridge that relays the session.

## Options

| | A: pause mid-handshake | **B: identity after the handshake** | C: sign the Noise static key |
|---|---|---|---|
| What is signed | `h` after the key tokens, before the payload | The final handshake hash | The signer's own Noise static public key |
| Where identity travels | Messages 2 and 3, as today | First encrypted transport messages | Messages 2 and 3 |
| Follows revision 34 | No: reads `h` early (section 5.2) | Yes: the method in section 11.2 | Yes |
| Library changes | Both vendored libraries, and any later replacement must offer the same hook | None to the handshake | None |
| Extra round trips | None | One for each handshake | None |
| Signature tied to one session | Yes | Yes | **No** |

**B is recommended.** It uses the specification's own method, needs no change to either handshake library, and keeps the protocol rule that a maintained library must be able to replace ours.

**A** is not shown to be insecure: I know of no attack on it, and signing the messages exchanged so far is a common design elsewhere. It is not recommended because it needs a written exception to "exactly as defined", changes to two copies of cryptographic code (Constitution XIII), and a hook that a replacement library may not have.

**C is not recommended.** The signature stays valid for as long as the Noise static key does. Someone who steals that one key, and has one earlier identity payload (any peer that completed a handshake received one), can pass as the node without the certificate key or the API key.

### What option B has to specify

```text
initiator                                   responder
    --- message 1 ------------------------------->
    <-- message 2 --------------------------------
    --- message 3 ------------------------------->     handshake ends; both have the final h
    <-- sealed: responder identity ---------------
    verifies, only then sends its own
    --- sealed: initiator identity -------------->     verifies
    <-- sealed: HandshakeResult or SessionAccepted
```

1. **Order.** The responder sends its identity first. The initiator sends its own only after the responder's identity passes. This keeps today's privacy rule: an initiator does not name itself to a responder it has not checked.
2. **Before both identities pass,** a stream is encrypted but not authenticated. Each side accepts only the expected identity message, with a size limit and a time limit. Anything else closes the stream. No application data, `HandshakeResult` or `SessionAccepted` is sent.
3. **Handshake payloads.** Messages 2 and 3 carry none **[ASSUMPTION]**. Features and limits move with the identity message.
4. **Signed input** names the role and the factor (F-2, F-3). Proposed **[ASSUMPTION]** on the exact strings: an ASCII label `mcpbridge/v1/<hop|e2e>/<initiator|responder>/<cert|apikey>` followed by the 32-byte final hash. The labels are a fixed list of eight, none is the start of another, and the hash length is fixed. The verifier builds the label from what it expects, never from the payload.
5. **Check order** as in F-1.
6. **Cost.** Today the initiator can receive the responder's acceptance after two round trips. Under B it takes three, on the hop and again on each session. This is counted from the message flow, not measured. It uses part of the 20 ms LAN budget assumed in SC-001-02.

## Findings that apply to the signature design

### F-1 Proof of possession must come before any trust action

The contract's order is: decode, check version, **rate certificate**, verify `cert_signature`. The protocol says a check is held and counted "only after the peer has proven that it holds the certificate key" (FR-001-21, added today). The contract does not say that nothing may happen at the rating step. If a hold, alert, pin or count is made there, anyone with a copy of a public certificate could raise alerts in its owner's name and fill that key's hold limit.

**Fix:** verify `cert_signature` first, then rate. Or state that rating only computes a result, and that nothing is held, counted, alerted, accepted or pinned before the signature passes.

### F-2 The certificate and API key factors can collapse into one

`cert_signature` and `api_key_signature` sign identical bytes. Both keys may be Ed25519, and no rule says they must differ. A node that uses one key for both would send the same signature twice, and one stolen private key would pass two of the three factors.

**Fix:** a different label for each factor, **and** refuse an API public key equal to the certificate's public key, when it is enrolled and when it is verified. Labels alone do not stop one key serving both.

### F-3 The signed input must name the signer's role

Under option B both sides sign the same final hash. With today's labels (`hop` or `e2e` only), their signature input is identical. The responder sends first, so an initiator with no certificate or API key of its own could return the responder's certificate and signatures as its own, and the signature checks would pass. A later check, such as `allowed_clients`, might stop it, but proof of possession must not depend on that.

**Fix:** put the role in the signed input (point 4 above), and refuse a peer that presents the verifier's own certificate or API key. Under option A the two hashes would differ, but the role label is still worth having.

### F-4 One library default accepts a signature made with no private key

The probe used a low-order Ed25519 public key (the identity point) and one fixed signature, against 100 unrelated random messages.

| Verifier | Accepted of 100 |
|---|---|
| `@noble/curves` 2.4.0, default settings | **100** |
| `@noble/curves` 2.4.0, `zip215: false` | 0 |
| Node's built-in `crypto` | 0 (on Node 26.13.1; **see the correction below**) |
| NSec 26.4.0 | 0 |

**Correction (2026-12-01):** the result for Node's built-in `crypto` holds only for Node 26, which the probe used. On Node 22.23.5, the version this project targets, the same test with the same key (the identity point) accepted **100 of 100**. With the other seven low-order keys, Node 22.23.5 accepted between 6 and 55 of 100 and Node 26.13.1 none. Both reported OpenSSL 3.5.9; why they differ was not examined. A verifier must refuse low-order keys itself.

This is the library's documented permissive mode (ZIP-215), not a reported CVE. It matters here because [ApiKey.Issue](../../src/dotnet/McpBridge.Domain/Trust/ApiKeys/ApiKey.cs#L51) checks only that an API public key is 32 bytes long. If a low-order key were enrolled, anyone who knew its key id could pass factor 2 on a Node verifier built with the defaults. The certificate factor would still be needed.

**Fix:** verify Ed25519 strictly in both stacks (`zip215: false` with `@noble`, which also refuses any low-order public key), refuse low-order keys at enrolment, and add a reject vector. Only the identity point was tested.

### F-5 No signature scheme is fixed, and library defaults do not interoperate

Neither the protocol nor the contract names a hash, an ECDSA encoding or an RSA padding.

| Case, library defaults | Result |
|---|---|
| Node `crypto` checks a .NET ECDSA signature (P-256, P-384, P-521) | 0 of 200 on each curve; 200 of 200 when told the IEEE P1363 encoding |
| .NET checks a Node `crypto` ECDSA signature (DER) | Fails; passes when told DER |
| `@noble/curves` checks 1 000 .NET ECDSA signatures on each curve | Refused 483, 473 and 469: exactly the "high-S" ones, in this and an earlier run. With `lowS: false`, all pass |
| .NET checks `@noble/curves` ECDSA signatures | 200 of 200 pass on each curve |
| Node `crypto` checks a .NET RSA-PSS signature | Fails by default (PKCS#1 v1.5); passes when told PSS |
| .NET checks a Node RSA-PSS signature | Fails with Node's default salt length; passes with a 32-byte salt |
| Ed25519, NSec, Node `crypto` and `@noble` | Valid signatures pass in every direction tried |

**Proposed scheme.** The verifier takes it from the public key it has parsed. The sender sends no algorithm field.

| Key | Signature |
|---|---|
| Ed25519 | Strict verification (F-4) |
| ECDSA P-256, P-384, P-521 | SHA-256, SHA-384, SHA-512; IEEE P1363, exactly 64, 96 or 132 bytes. Accept both high and low S |
| RSA 3072 or more | PSS with SHA-256, MGF1 with SHA-256, 32-byte salt, set when signing and when verifying. Never PKCS#1 v1.5 |

Accepting both S values means a valid ECDSA signature can be turned into a second valid one without the key. Signature bytes must never be used as an identifier or to detect replays. Both stacks need shared **accept and reject** vectors. ECDSA and RSA-PSS signatures differ each time, so their vectors test verification; the signed input bytes can be compared exactly. T001-005 has C# generate the vectors, so they prove interoperability only when each stack also verifies what the other signs.

### F-6 Keys that may be accepted have no way to prove possession

A held check needs proof of possession first (FR-001-21), and an accepted certificate has to verify its signature. But:

- A weak key rates WARN, so an operator may accept it ([ADR 0023](../adr/0023-weak-keys-are-held-and-shown-as-a-risk.md)). The [compliance register](crypto-compliance-register.md) says ECDSA "MUST use P-256 or stronger, never P-192/P-224". **These two rules conflict.**
- A key type that is not allowed also rates WARN (FR-001-05, [ADR 0025](../adr/0025-p384-and-p521-meet-the-minimum-key-policy.md)). No signature scheme exists for such types.
- `@noble/curves` 2.4.0 exports no P-224. Node's built-in `crypto` would be needed. P-224 was not tested in either stack.

| Choice | Effect |
|---|---|
| **1 (recommended).** Define schemes for the weak keys that can be held (RSA below 3072 with the same PSS settings; named weak curves), used only to check possession. A key with no defined scheme is rejected. | Keeps the decision to hold weak keys. Needs a new ADR, because "not allowed" types would no longer be held, and a bounded exception in the register. Which weak curves are in the list is also to be decided. |
| 2. Reject every key below policy. | Simpler, but reverses ADR 0023. |

### F-7 The protocol text leaves out RSA

The protocol describes "two Ed25519 or ECDSA signatures", while its minimum key policy allows RSA 3072 certificates. Fix it together with F-5.

### F-8 Features are not covered by the identity signatures

The signatures cover a label and the hash. They do not cover the other payload fields: certificate chain, API key id, features and limits. The protocol and the threat model say "features are inside the signed handshake". The accurate statement is that features are protected by Noise's authenticated encryption, on a stream whose identity the signatures bind to that handshake. Under B the same holds for the sealed identity message. I recommend correcting the wording, not signing the fields.

## Security assumptions and claims affected

"Today" means as written. Nothing here has been changed.

| Where | What it says | Today | With B and the fixes |
|---|---|---|---|
| Constitution II; "Security rules" in `CLAUDE.md` and its Copilot mirror; the `ciso-reviewer` agents | Identity is proven inside the Noise XX handshake with the identity payload | Factors 1 and 2 cannot be built as specified | Needs amending to say plainly "on the Noise session, bound to its handshake hash". Do not rely on a loose reading of "inside" |
| Protocol, Handshake: identity bullets | Messages 2 and 3 carry the identity; signatures are Ed25519 or ECDSA | Cannot be built; leaves out RSA | Rewritten |
| Protocol, Handshake: channel binding | Proofs "cannot be replayed or spliced onto another connection" | No buildable design behind it | Holds across sessions; the role label is also needed within one (F-3) |
| Protocol, certificates and API keys | The signature proves possession | Not true for a Node verifier with default settings and a low-order key | Holds with strict verification and the enrolment check |
| Protocol, held check limits; FR-001-21 | Counted only after proof of possession | Contract order does not ensure it; some keys cannot prove it | Holds with F-1 and F-6 |
| Protocol, Session handshake, steps 2 to 4 | Identity in messages 2 and 3; `SessionAccepted` is the first sealed message | Cannot be built | Identity messages come first |
| Protocol and `.proto` comments on `IdentityPayload` | Sent inside messages 2 and 3; `sig(label ‖ handshake_hash)` | Cannot be built | Comments and labels change; its field numbers need not. **Correction (2026-12-01):** carrying it takes two new fields, `HopMessage.identity` and `E2eMessage.identity` |
| Protocol API2 row; [threat model](threat-model.md) line 9 | The API key signs the handshake hash | Design statement, not built | Holds with F-2 and F-4 |
| Protocol Downgrade row; threat model line 23 | Features are inside the signed handshake | Not accurate | Reworded (F-8) |
| [ADR 0002](../adr/0002-noise-xx-for-hop-and-end-to-end-identity.md) | Messages 2 and 3 carry signatures over the handshake hash | Cannot be built | A new ADR supersedes it; Noise XX stays |
| Spec 001: summary, US1, FR-001-02, contract | The same as ADR 0002 | Cannot be built | Rewritten. The "different hash" scenario still applies; the label scenario grows to roles and factors |
| Spec 001: T001-005 to T001-008, T001-022; spec 003: T003-018 | Vectors, wrapper, signer, Node parity, limits in the identity payload | T001-006 as written has no signing value to expose | Revised. `testvectors/noise/` does not exist yet |
| Spec 004: FR-004-01 | Identity payloads in the end-to-end handshake | Cannot be built | Same change as the hop. FR-004-04 is unaffected, but the channel name is not secret |
| [C# Noise notice](noise-dotnet.md) | Every hop and session authenticates with this suite | Design statement; the notice says signing is not built | Check wording when B is applied |

**Not affected:** the choice of Noise XX and its suite, transport encryption, the published handshake vectors, IP approval (factor 3) as a rule, and the rule that no bearer or shared-secret keys exist. The [resume review](../../specs/004-e2e-sessions/resume-security-review.md) already treats the old handshake hash as public (RA-2).

## Decisions needed

All four were decided on 2026-12-01.

1. **A or B?** **Decided (2026-12-01): B.** The owner's words: "B, don't mix user Id verification with traffic authentication". Asked how far the second part goes, the owner chose the new node design only: ADR 0027 and ADR 0028 stay as accepted. ADR 0030 and Constitution 2.12.0 record both.
2. **The signed input and separate keys** (F-2, F-3): role and factor in the label, and refuse equal keys. Recommended: yes. **Decided: yes.** F-3 also proposed refusing a peer that presents the verifier's own certificate or API key; that was not asked and stays open.
3. **The signature scheme** in F-5, with strict Ed25519 and the enrolment check (F-4). Recommended: yes. **Decided: yes.**
4. **Weak and not-allowed keys** (F-6). Recommended: choice 1. **Decided: choice 1** (ADR 0031). The list of weak curves is still open, so each is rejected for now.

F-1, F-7 and F-8 are corrections that follow from the protocol's own rules; they can go in the same change.

After the decisions, documents change first: the new ADR, constitution and its mirrors, protocol, `.proto` comments, specs 001, 003 and 004, the contract, the threat model and the register. Tests and code follow.

## Evidence and limits

- **Specification:** [noise.html](https://noiseprotocol.org/noise.html), revision 34, downloaded and quoted from sections 5.2 and 11.2.
- **Code:** read both vendored handshake implementations, the planned wrapper and `ApiKey.Issue`. A search of the first-party source found no code that runs the handshake or makes or checks identity signatures.
- **Probes:** throwaway programs, not kept in the repository, run with .NET, NSec 26.4.0, `@noble/curves` 2.4.0 and Node 26.13.1. **The project targets Node 22, which was not tested.** Signatures are random, so the high-S counts change between runs; in each run the refused ones were exactly the high-S ones.
- **Not done:** no formal analysis or external review of option B; no test of low-order points other than the identity point; no P-224 or weak RSA interoperability test; the extra round trip was not measured. The reflection in F-3 and the hold abuse in F-1 are reasoned from the design, since no code exists to try them on.
- The protocol already requires an external cryptographic review before 1.0. This change should be in its scope.
