# Identity vectors

Vectors for how nodes prove identity ([ADR 0030](../../docs/adr/0030-node-identity-after-the-noise-handshake.md), [ADR 0032](../../docs/adr/0032-rsa-keys-have-size-and-exponent-limits.md); FR-001-23, FR-001-25, FR-001-29). The [contract](../../specs/001-trust-handshake/contracts/identity-payload.md) describes the signed input and the order of checks.

| File | Holds |
|---|---|
| `identity-signed-input.json` | The eight signed inputs, byte for byte, over one fixed handshake hash |
| `identity-ed25519.json` | Ed25519 signatures that must pass and must fail, with every encoding of a low-order key, a low-order `R` and two cases that only an equation with the cofactor accepts |
| `identity-ecdsa.json` | The same for P-256, P-384 and P-521, in IEEE P1363 form |
| `identity-rsa.json` | The same for RSA-PSS, with the sizes 2048, 3072 and 8192 bits and the public exponent 1 case |

## One signature vector

| Field | Meaning |
|---|---|
| `scheme` | The scheme the vector exercises. A verifier takes the scheme from the key, never from a field of the peer |
| `kind` | `valid`, or why it must fail |
| `expected` | `accept` or `reject` |
| `public_key_spki_hex` | The public key, as SubjectPublicKeyInfo. An API key is its last 32 bytes |
| `message_hex` | The signed input that the verifier builds from what it expects |
| `signature_hex` | The signature under test |
| `signed_message_hex`, `signed_hash`, `salt_length` | Where present, what the signature really was made over or with |

A `reject` vector verdict is the result of the whole identity signature check, not of one library call. **Some libraries accept signatures that must be rejected**, so a verifier needs its own key rules:

| Case | Measured on 2026-12-01 to accept it |
|---|---|
| RSA public exponent 1 (`exponent-1`) | .NET 10 on Windows, and `node:crypto` on Node 22.23.5 and 26.13.1 |
| Ed25519 low-order keys, with an ordinary `R` (`low-order-key`) | `node:crypto` on Node 22.23.5 and `@noble/curves` 2.4.0 with its default settings, for all 14 encodings |
| An Ed25519 low-order `R` (`low-order-r`) | `node:crypto` on Node 22.23.5, and `@noble/curves` with its default settings |
| An Ed25519 signature that needs the cofactor (`needs-the-cofactor`) | `@noble/curves` with its default settings. In strict mode it accepted signatures of this kind too |

The `rsa-2048` case verifies. Rating that key as weak, and holding it, is a separate check.

## What these vectors do not cover

- **Every possible edge case.** These are chosen cases, not a proof that two libraries agree on every input. The Ed25519 rule is [ADR 0033](../../docs/adr/0033-ed25519-verification-without-the-cofactor.md).
- **Signing.** The files hold no private key, because private keys are never written to the repository. They test verification and the signed input. That each stack verifies what the other signs is shown with keys made during the test (T001-048).
- **RSA key limits.** Only exponent 1 is here. Both sides of each limit are tested with T001-056.
- **The handshake.** The hash here is a fixed test value, not the result of a handshake. The Noise handshake vectors are with the copied libraries.

## Origin

Generated once on 2026-12-01 with .NET 10 (`System.Security.Cryptography`) and NSec 26.4.0 on Windows, with keys made for that run and not kept. The generator is not in the repository. Salt lengths and the SHA-384 case that .NET cannot be asked for were encoded as RFC 8017 describes. The Ed25519 `needs-the-cofactor`, `low-order-r` and `low-order-key` cases need point arithmetic, so they were made the same day with `@noble/curves` 2.4.0 on Node 22.23.5; a low-order key case is a signature that satisfies the equation without the cofactor, so that only the check of the key refuses it. The files are frozen: a change needs a spec update.

`tests/dotnet/McpBridge.Infrastructure.Tests/Crypto/Signatures/IdentityVectorTests.cs` checks that each vector gets the verdict it names from the platform library, `exponent-1` apart, and that each rejected one fails for the reason it names. For `needs-the-cofactor`, `low-order-r` and `low-order-key` it checks only what the bytes show: which of the key and `R` is of low order. That a looser check accepts them was shown once with `@noble/curves`; T001-022 keeps showing it. It was run on Windows only. The files were also checked once with `node:crypto` and `@noble/curves` on Node 22.23.5 and 26.13.1; the Node tests that keep checking them are T001-022 and T001-048.
