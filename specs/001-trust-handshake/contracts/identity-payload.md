# Contract: identity messages and signed input

> **Not built.** This follows [ADR 0030](../../../docs/adr/0030-node-identity-after-the-noise-handshake.md), which is accepted. The protocol's Handshake section is normative. RSA keys follow the limits of [ADR 0032](../../../docs/adr/0032-rsa-keys-have-size-and-exponent-limits.md), which is accepted.

Wire type: `IdentityPayload` in `proto/mcpbridge/v1/mcpbridge.proto`. Its fields are unchanged. It is carried in `HopMessage.identity` on a hop and in `E2eMessage.identity` end to end. It has no user field (FR-001-27).

## Order

The Noise XX handshake comes first, with empty payloads. Then, as Noise transport messages: the responder's identity, the initiator's identity, then `HandshakeResult` or `SessionAccepted`.

## Signed input

For `cert_signature` and `api_key_signature`:

```
signed input = label || handshake_hash
label          = ASCII, no terminator, one of the eight values below
handshake_hash = the final Noise h, 32 bytes, read after the handshake has ended
```

| Leg | Signer | `cert_signature` label | `api_key_signature` label |
|---|---|---|---|
| Hop | Initiator | `mcpbridge/v1/hop/initiator/cert` | `mcpbridge/v1/hop/initiator/apikey` |
| Hop | Responder | `mcpbridge/v1/hop/responder/cert` | `mcpbridge/v1/hop/responder/apikey` |
| End to end | Initiator | `mcpbridge/v1/e2e/initiator/cert` | `mcpbridge/v1/e2e/initiator/apikey` |
| End to end | Responder | `mcpbridge/v1/e2e/responder/cert` | `mcpbridge/v1/e2e/responder/apikey` |

The verifier builds the label from the leg it is on and the role it expects of the peer. Nothing the peer sends changes it.

## Signature bytes

The verifier takes the scheme from the key it parsed: the leaf certificate's key for `cert_signature`, the enrolled public key of `api_key_id` for `api_key_signature` (Ed25519). The schemes are in the protocol's Signature schemes table (FR-001-25, FR-001-26). For Ed25519, the 14 encodings of low-order points, which neither the key nor `R` may be, are listed in [ADR 0033](../../../docs/adr/0033-ed25519-verification-without-the-cofactor.md). Signature bytes are never used as an identifier or to detect a replay.

## Verification order

1. Message size (one Noise message), decoding, `protocol_version`.
2. Every RSA key in the certificates sent is within the limits (FR-001-29) and the leaf key has a signature scheme, or the certificate is rejected (`CERT_INVALID`). No signature has been verified yet.
3. `cert_signature` verifies, or the stream closes (`UNAUTHENTICATED`). Until here nothing is held, counted, alerted, accepted or pinned.
4. The certificate is rated (trust policy and revocation). REJECT closes; WARN holds.
5. `api_key_id` is found; its public key differs from the certificate's public key; `api_key_signature` verifies; the key is valid and has the scope.

## Vectors

`testvectors/noise/identity-*.json` (T001-005; [what they hold](../../../testvectors/noise/README.md)): the eight signed inputs byte for byte from a fixed handshake hash, and for each scheme signatures that must pass and signatures that must fail, the Ed25519 cofactor and low-order cases of ADR 0033 included. Among the failing ones: another role's label, another factor's label, the other leg's label, ECDSA in DER form, RSA PKCS#1 v1.5, and a signature under a low-order Ed25519 key.
