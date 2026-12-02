# ADR 0032: RSA certificate keys have size and exponent limits

Status: Accepted · Date: 2026-12-01 · Source: David, 2026-12-01 · Changes part of [ADR 0030](0030-node-identity-after-the-noise-handshake.md), [ADR 0031](0031-a-weak-key-is-held-only-if-its-proof-is-defined.md), [ADR 0023](0023-weak-keys-are-held-and-shown-as-a-risk.md) and [ADR 0025](0025-p384-and-p521-meet-the-minimum-key-policy.md)

## Context

A verifier checks the certificate signature before it rates the certificate (ADR 0030), so a peer that has proven nothing chooses the key for that check. No rule limited an RSA key's size or public exponent. The libraries were measured on 2026-12-01 ([evidence](#evidence)):

- With public exponent 1, Node 22, .NET 10 and .NET 11 all accepted a signature **made without any private key**. Whoever held a copy of such a certificate would pass its proof of possession.
- .NET and Node disagreed: with a 3 072-bit key, Node accepted public exponents longer than 64 bits and .NET refused them.
- All three accepted a 522-bit key, which ADR 0031 would let an operator approve.
- Very large keys were a smaller risk than expected: all three stopped at 16 384 bits.

## Owner's rulings (2026-12-01)

1. The largest RSA key is 8 192 bits. 16 384 was offered and not chosen.
2. The public exponent is odd, at least 65 537 and at most 64 bits long. These two limits apply to the whole certificate chain too.
3. RSA keys below 2 048 bits are rejected.

## Acceptance

On 2026-12-01 the owner accepted this record with its two assumptions: the smallest size applies to every certificate in the chain, and a certificate that the platform adds is checked once the chain is built. The open question stays open, and the statement about older root certificates stays unchecked. Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.

## Decision

An RSA certificate key is within the limits only if all of these hold:

| Part | Limit |
|---|---|
| Modulus length | 2 048 to 8 192 bits |
| Public exponent | Odd, from 65 537 up to 2^64 − 1 |

- A certificate with a key outside the limits is rated REJECT, closed with `CERT_INVALID` and never held.
- The limits, the smallest size included, apply to the leaf key and to the key of every other certificate in its chain.
- Each stack checks the limits in its own code, so that they do not depend on a platform's.
- For the certificates that the peer sends, the check comes **before any signature is verified** with any of their keys, as part of step 2 of ADR 0030's order of checks. A certificate that the platform adds while building the chain, from a store or by fetching it, is checked once the chain is built and before the result is used: it cannot be checked earlier, because the platform may verify with it while building.
- The limits are on keys. They do not change which algorithms a certificate authority may use to sign a certificate.

### What this changes

| Rule | Before | After |
|---|---|---|
| Minimum key policy, RSA (ADR 0025) | 3 072 bits or more | 3 072 to 8 192 bits, with an allowed exponent |
| Weak RSA key that can be held (ADR 0023, ADR 0031) | Any size below 3 072 bits that can make the signature | 2 048 to 3 071 bits, with an allowed exponent |
| RSA signature scheme (ADR 0030) | The same scheme | Unchanged, within these limits |

The compliance register's exception for verifying a weak key's proof narrows to RSA from 2 048 to 3 071 bits.

## Evidence

Throwaway programs, not kept in the repository, loaded a certificate, took its key and verified an RSASSA-PSS signature with SHA-256 and a 32-byte salt. 37 cases. Test keys were built from many small primes, so that real signatures could be made at any size; verification cost does not depend on how the modulus factors. Where a real signature was accepted, it was refused for a changed message. Times are medians for refusing a random signature, certificate loading included.

| RSA key (public exponent) | Node 22.23.5, OpenSSL 3.5.9 | .NET 10.0.15 and 11.0.0 | Time |
|---|---|---|---|
| 521 bits (65537) | No signature of this form fits; random refused | The same | Under 0.1 ms |
| 522 and 1 024 bits (65537) | Accepted | Accepted | Under 0.1 ms |
| 3 072 bits (65537) | Accepted | Accepted | About 0.1 ms |
| 8 192 bits (65537) | Accepted | Accepted | 0.30 to 0.36 ms |
| 8 192 bits (64-bit exponent) | Accepted | Accepted | 0.94 to 1.07 ms |
| 16 384 bits (65537; 64-bit exponent) | Accepted | Accepted | 1.1 to 1.3 ms; about 4 ms |
| 16 392 to 131 072 bits (65537) | Real signature refused | Key refused | Under 0.1 ms |
| 4 096 to 16 384 bits (exponents of 65 and 256 bits, and as long as the modulus) | Real signature refused | Key refused | Under 0.1 ms |
| 3 072 bits (the same longer exponents) | **Accepted** | **Key refused** | Node: up to 5 ms |
| 3 072 bits (exponent 3 or 17) | Accepted | Accepted | Under 0.1 ms |
| 3 072 bits (exponent 1, signature made with no key) | **Accepted** | **Accepted** | |
| 3 072 bits (exponent 65536, even) | Random refused; no real signature exists | The same | |

Limits of the evidence: one Windows 11 computer with a 12th-generation Intel Core i5. Linux was not tested, where .NET uses another cryptography library, and neither was a Node built on a system library. Chain building was not tested. The times were not compared with the cost of a whole handshake. Node came from the official download, with its checksum and Windows signature checked.

The lower exponent limit matches FIPS 186-5, which requires an odd exponent above 2^16 and below 2^256. This was read in a [Linux kernel patch discussion](https://lore.kernel.org/lkml/4502349.tsrQG4AIub@tauon.chronox.de/t/) that cites it, not in the NIST document. This record stops at 64 bits, above which .NET on Windows refused the exponents tested.

## Options not chosen

| Option | Reason |
|---|---|
| A largest size of 16 384 bits | It keeps every size that passed, at about four times the cost of 8 192 bits with exponent 65537 |
| Only the libraries' own limits | They differ between .NET and Node, accept exponent 1 and accept 522-bit keys |

## Consequences

- Keys above 8 192 bits are refused, 15 360-bit keys included.
- A chain that includes a certificate outside the limits is refused, even if a store trusts it. Some older public root certificates are believed to use exponent 3 **[ASSUMPTION]**: from memory, not checked. A chain that ends at one would be refused.
- The code changes with T001-056 and the shared vectors with T001-005. They must test both sides of each limit, and a signature under exponent 1 must be refused.
- Signing and verification (T001-008, T001-048) are no longer blocked by a missing limit.

## Open questions

- The limits cover node certificates. Should they also cover the other RSA keys that a node verifies with: the keys of certificate revocation lists and OCSP answers that are not in the chain, and the keys of identity providers for user tokens (ADR 0027, ADR 0028)?
