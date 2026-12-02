# ADR 0033: Ed25519 is verified without the cofactor, and low-order keys and R are refused

Status: Accepted · Date: 2026-12-01 · Source: David, 2026-12-01 · Says what "verified strictly" means in [ADR 0030](0030-node-identity-after-the-noise-handshake.md)

## Context

ADR 0030 says that Ed25519 is "verified strictly" and that a low-order public key is refused. It does not say which verification equation is used. RFC 8032 allows two: with the cofactor, `[8][S]B = [8]R + [8][k]A`, and without it, `[S]B = R + [k]A`. While the shared vectors were written, the libraries disagreed ([evidence](#evidence)).

## Owner's ruling (2026-12-01)

Verify without the cofactor ("cofactorless"). The recommendation that was accepted said: .NET stays on its planned library, Node can use its built-in `crypto` with our own check of low-order keys, and `@noble/curves` does not verify identity signatures. The alternative, accepting with the cofactor, was offered and not chosen.

**The recommendation was incomplete.** With a low-order `R`, Node 22's `crypto` and .NET still disagreed. The second rule below closes that. The ruling did not cover it.

## Acceptance

On 2026-12-01 the owner accepted this record, rule 3 on a low-order `R` included, which was proposed as an assumption. The statement under Options not chosen about NSec stays unchecked. With the acceptance, the owner asked to resolve the cofactor in the next round. That is recorded under Follow-up; the rules below stand. Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.

## Decision

For identity signatures:

1. The equation is `[S]B = R + [k]A`, without the cofactor, with `S` below the group order. This is the ruling.
2. A public key of low order is refused in **any** encoding, at enrolment and at verification. ADR 0030 already refuses low-order keys.
3. A signature whose `R` is of low order is refused, in any encoding. The ruling did not cover this; the acceptance does. An honest signer picks `R` at random, so in practice it never produces one.
4. A verifier does not rely on a library for rules 2 and 3 unless the shared vectors show that the library refuses those cases.

There are exactly 14 encodings of low-order points, so rules 2 and 3 need no point arithmetic: compare the 32 bytes with this list.

| Kind | Encodings (hex) |
|---|---|
| Canonical (8) | `0100000000000000000000000000000000000000000000000000000000000000`<br>`ecffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff7f`<br>`0000000000000000000000000000000000000000000000000000000000000000`<br>`0000000000000000000000000000000000000000000000000000000000000080`<br>`26e8958fc2b227b045c3f489f2ef98f0d5dfac05d3c63339b13802886d53fc05`<br>`26e8958fc2b227b045c3f489f2ef98f0d5dfac05d3c63339b13802886d53fc85`<br>`c7176a703d4dd84fba3c0b760d10670f2a2053fa2c39ccc64ec7fd7792ac037a`<br>`c7176a703d4dd84fba3c0b760d10670f2a2053fa2c39ccc64ec7fd7792ac03fa` |
| `y` not reduced, or `x` of zero with the sign bit set (6) | `0100000000000000000000000000000000000000000000000000000000000080`<br>`ecffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff`<br>`edffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff7f`<br>`edffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff`<br>`eeffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff7f`<br>`eeffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff` |

That the list is complete rests on this: an unreduced `y` fits in 255 bits only when it is below 19 after reduction, and among the low-order values of `y` only 0 and 1 are; `x` is zero only for `y` of 1 and of minus 1. Each of the 14 was checked to decode to a low-order point.

**A key with only a low-order part** (a large-order key with a low-order point added) is not a low-order key and is not refused. Its holder's signatures pass or fail by the equation, the same way in both stacks as measured.

## Evidence

Throwaway programs, 2026-12-01, with NSec 26.4.0 on .NET 10 (Windows 11), `node:crypto` on Node 22.23.5 and 26.13.1 (both report OpenSSL 3.5.9) and `@noble/curves` 2.4.0. Signatures were made with keys that were not kept.

| Signature | Needs the private key | NSec | `node:crypto`, Node 22 | `node:crypto`, Node 26 | `@noble` strict |
|---|---|---|---|---|---|
| `R` carries a low-order part | Yes | Refused | Refused | Refused | **Accepted** |
| The public key carries a low-order part, and the equation without the cofactor fails | Yes | Refused | Refused | Refused | **Accepted** |
| `R` is the identity point | Yes | Refused | **Accepted** | Refused | **Accepted** |
| Low-order key in any encoding, ordinary `R` | **No** | Refused | **Accepted, 280 of 280** | Refused | Refused, all 14 |

**Comparison with the whole rule.** 2 600 cases of two sorts: signatures from key holders, under ordinary keys and keys with a low-order part, with an ordinary `R`, an `R` with a low-order part or a low-order `R`; and signatures made with no key, under every encoding of a low-order key, with a low-order or an ordinary `R`. "`node:crypto` accepts, and neither the key nor `R` is on the list" gave NSec's verdict in **all 2 600**, on both Node versions. `node:crypto` alone differed from NSec in 617 cases on Node 22.23.5 and in none on Node 26.13.1. Why the two versions differ was not examined.

On the shared vectors, the same rule (with the RSA key limit for the exponent 1 case) gave the expected verdict for all 70 signatures on both versions. `node:crypto` alone missed 16 on Node 22.23.5 and 1 on Node 26.13.1.

**Not tested:** Linux; other versions of these libraries; any case outside the families above. This is a comparison by sample, not a proof that the implementations agree on every input.

## Follow-up: the cofactor value (2026-12-02)

A [plain-language note](../security/ed25519-cofactor-explained.md) explains this for readers who are not cryptographers.

The owner asked for the minimum and maximum recommended values, "or if needed to keep it on 0". After the standards were read, the ruling was "keep 0". **No rule of this record changes.**

What the standards say. The verifier multiplies by 2^c: c is 3 for Ed25519 and 2 for Ed448 (FIPS 186-5, 7.1).

| Source | Wording |
|---|---|
| RFC 8032, 5.1.7 | "It's sufficient, but not required, to instead check [S]B = R + [k]A'." |
| RFC 8032, 8.8 | "any signature that meets the non-multiplied equation will satisfy the multiplied one" |
| FIPS 186-5, 7.7, step 3 | Check [2^c t]G = [2^c]R + [2^c u]Q'. "It's sufficient, but not required, to instead check [t]G = R + [u]Q'." |

- For Ed25519 the values are **0** (no multiplication) and **3** (the multiplied form). Nothing is defined between them. Neither standard recommends one: RFC 8032 has no MUST, SHOULD or RECOMMENDED on this. A paper that the owner attached ([arXiv 2308.15009](https://arxiv.org/abs/2308.15009)) says that standards "recommend" the multiplied form; that is the paper's reading, not the standards' words.
- The value is **0 and fixed**. It is not a setting: both stacks must use the same one, and a choice by an operator could split them.
- Everything accepted at 0 is accepted at 3, so a verifier that follows the main equation of either standard also accepts what ours accepts. We refuse a few signatures that it accepts, which only the holder of the private key can make (the two `needs-the-cofactor` vectors).
- Both standards reject, when a point is decoded, a `y` that is not below p, and an `x` of zero with its sign bit set (RFC 8032, 5.1.3; FIPS 186-5, 7.3). Six of the 14 low-order encodings are of that kind. `node:crypto` on Node 22.23.5 accepted signatures under them, so it does not follow the rule there. The list check refuses them either way.
- Neither standard requires refusing small-order keys or `R`. Rules 2 and 3 go beyond them.
- The paper warns that a cofactorless verifier that does not reduce the hash before multiplying can disagree with another on mixed-order keys. The 2 600 cases above included mixed-order keys, with no difference between NSec and `node:crypto`. That is a sample.

Limits: the text of FIPS 186-5 was extracted from its PDF with a tool, which dropped superscripts; "2c" there is read as 2^c, as in RFC 8032. NIST's list of planned corrections for FIPS 186-5 has no EdDSA item. The statement under Options not chosen about NSec stays unchecked.

## Options not chosen

| Option | Reason |
|---|---|
| With the cofactor | NSec refused those signatures, and no setting of it that accepts them is known to the author **[ASSUMPTION]** |
| Without the cofactor, and no rule for `R` | Node 22 and .NET disagree |

## Consequences

- .NET verifies with NSec, as planned. NSec imported the canonical low-order keys without an error and refused them only when it verified, so enrolment needs our own check (T001-052).
- Node can verify with `node:crypto` and the list above. No new library is needed.
- `@noble/curves` does not verify identity signatures: it uses the cofactor in both of its modes. The Noise library's use of other `@noble` functions is not affected.
- The shared vectors hold these cases (`testvectors/noise/identity-ed25519.json`).
- The rule covers identity signatures. Other Ed25519 uses, such as operator signatures and user tokens, are not covered.
