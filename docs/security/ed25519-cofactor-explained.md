# Ed25519 and the cofactor, explained

A plain-language note for the project owner and for collaborators who are not cryptographers. The decision is [ADR 0033](../adr/0033-ed25519-verification-without-the-cofactor.md). The rule is FR-001-25 in [spec 001](../../specs/001-trust-handshake/spec.md). The test cases are in [testvectors/noise/](../../testvectors/noise/README.md).

## In one minute

- Nodes prove who they are by signing with Ed25519. The other side checks the signature with an equation.
- The standards give **two versions of that check**. One multiplies every term by 8 first. The other does not. Both are allowed. **This project always uses the one that does not.** In the standards' notation, that is the value `c = 0`.
- For every honest signature, both versions give the same answer. They differ only for specially crafted signatures that need the signer's private key. So this is not about someone breaking in. It is about our two stacks, .NET and Node, giving the same answer.
- Some libraries accept forged signatures for a short list of weak keys and values. Our verifier refuses those itself.

## The words

| Word | Meaning here |
|---|---|
| Cofactor | The Ed25519 curve has 8 times as many points as the part used for signatures. That factor, 8, is the cofactor |
| Low-order point | One of 8 special points that act like "zero" when added to themselves a few times. Honest keys and signatures never use them. An attacker can |
| The 14 encodings | The 8 low-order points can be written as bytes in 14 different ways. [ADR 0033](../adr/0033-ed25519-verification-without-the-cofactor.md) lists them all |
| `R` and `S` | The two halves of a signature. `R` is a point, `S` is a number |
| `k` | A number that comes from hashing `R`, the public key and the message |
| Mixed-order key | A normal key with a low-order point added. It is not refused by itself |

## The two checks

The signature is checked against the base point `B` and the public key `A`:

```text
without the cofactor (c = 0):   S·B  =  R  +  k·A
with the cofactor    (c = 3):   8·S·B  =  8·R  +  8·k·A
```

Anything that passes the first check also passes the second (RFC 8032, 8.8). The reverse is not true.

| `c` | Multiplier | What the standards say | Who uses it |
|---|---|---|---|
| **0** | None | "It's sufficient, but not required, to instead check [S]B = R + [k]A'" (RFC 8032, 5.1.7; FIPS 186-5 says the same in 7.7) | The .NET library (NSec) and Node's built-in `crypto`, on Node 22 and 26. **This project** |
| 1 or 2 | 2 or 4 | Nothing | Nobody |
| **3** | 8 | The main equation of both standards | `@noble/curves`, a Node library, in both its modes |

Neither standard recommends one form. A paper cited in ADR 0033 says that they do; that is the paper's reading, not their words.

## Where the two checks differ

Two crafted signatures pass the check with the cofactor and fail the one without it. **Only the holder of the private key can make them**:

1. A signature whose `R` has a low-order point added.
2. A signature under a public key that has a low-order point added.

Our test cases `needs-the-cofactor` hold both, and expect a **reject**. The .NET library and Node's `crypto` reject them. `@noble/curves` accepts them.

## Why we keep it at 0

- **Both stacks must give the same answer.** At 0 they do, using the libraries we already plan to use. At 3, the .NET side would need another way to verify, and I know of no setting in NSec for that. This is not verified.
- **It is fixed, not a setting.** If an operator could change it, two nodes could disagree.
- **The cost is small.** We refuse a few signatures that the other check would accept. Honest signers never produce them.

## The extra rules we added

Real libraries differ on the weak values, so the project does not leave them to the libraries:

- **A low-order public key is refused, in all 14 encodings.** With such a key, anyone can forge a signature without any private key. Node's `crypto` on Node 22.23.5 accepted these forgeries. On Node 26.13.1 it did not.
- **A signature with a low-order `R` is refused.** Node's `crypto` on Node 22.23.5 accepted one from the key's holder, and .NET refused it.
- **`S` must be below the group order.** Both standards say so.

Neither standard requires refusing small-order keys or `R`. These rules go beyond them. With them, Node's `crypto` matched .NET in all 2 600 test cases we compared. Without them, it differed in 617 of those cases on Node 22.

## What has not been shown

- The 2,600 cases are a sample, not proof that the libraries agree on every input.
- Everything ran on Windows. Linux was not tested.
- Why Node 22 and Node 26 differ was not examined.
- The text of FIPS 186-5 was read from its PDF with a tool, which lost the superscripts, so "2c" in it is read as 2^c.
- This note covers identity signatures only. Other Ed25519 uses, such as operator signatures and user tokens, are not covered.

## If you want to change it

A change needs a new decision record that supersedes ADR 0033. It would change FR-001-25 and the protocol's signature table, and the two `needs-the-cofactor` test cases would then expect an accept. The .NET side would need a different way to verify.

## Where to look

| What | Where |
|---|---|
| The decision, the evidence and the 14 encodings | [ADR 0033](../adr/0033-ed25519-verification-without-the-cofactor.md) |
| The rule in the protocol | [Signature schemes](../protocol/mcpbridge-protocol-v0.3.md) |
| The test cases and what they show | [testvectors/noise/README.md](../../testvectors/noise/README.md) |
| How identity is proven at all | [ADR 0030](../adr/0030-node-identity-after-the-noise-handshake.md) and the [analysis](identity-signature-analysis.md) |
| Library risks | [crypto-compliance-register.md](crypto-compliance-register.md) |
| The standards | [RFC 8032](https://datatracker.ietf.org/doc/html/rfc8032), [FIPS 186-5](https://csrc.nist.gov/pubs/fips/186-5/final) |
