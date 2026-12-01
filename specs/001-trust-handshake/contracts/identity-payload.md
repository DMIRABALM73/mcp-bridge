# Contract: identity payload and signature input

> **Blocked (2026-11-30): do not implement.** The signature input below cannot be built, and the verification order needs correcting. The definitions are unchanged until the owner decides; see [the analysis](../../../docs/security/identity-signature-analysis.md).

Wire type: `IdentityPayload` in `proto/mcpbridge/v1/mcpbridge.proto` (unchanged by this feature).

Signature input, for both `cert_signature` and `api_key_signature`:

```
label || handshake_hash
label = "mcpbridge/v1/hop" | "mcpbridge/v1/e2e"   (ASCII, no terminator)
handshake_hash = Noise h after message 2 (responder) or message 3 (initiator)
```

[ASSUMPTION] The hash used by each side is the Noise `h` value at the point the payload is written, so message 2 and message 3 signatures differ. Vectors in `testvectors/noise/identity-*.json` fix this.

Verification order: decode payload -> check `protocol_version` -> rate certificate (TrustPolicy) -> verify `cert_signature` with the leaf key -> look up `api_key_id` -> verify `api_key_signature` -> check scopes.
