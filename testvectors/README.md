# Shared test vectors

Byte-level vectors that both stacks MUST pass before any interop claim (constitution VII). Each vector is a JSON file with hex fields, plus a `.bin` where the raw bytes matter.

| Folder | Contents | Owner spec | Milestone |
|---|---|---|---|
| `crc32c/` | CRC-32C (Castagnoli) inputs and expected values | 003 | M1 |
| `engine/` | Engine address policy and neutral-to-engine call translation (JSON cases, not byte-level) | 008 | M1 |
| `noise/` | Cacophony `Noise_XX_25519_ChaChaPoly_SHA256` vectors, plus our identity vectors: signed input bytes, and accept and reject signatures for each scheme ([noise/README.md](noise/README.md); ADR 0030). The cacophony vectors are with the copied libraries | 001 | M1 |
| `frames/` | Encoded `Frame`, `HopMessage`, `E2eMessage` with known bytes | 003 | M1 |
| `lem/` | Sealed chunked messages, compressed and uncompressed, with known payload and request CRCs | 004, 005 | M1 |
| `channel-name/` | Handshake hash -> `EMCH-` + 8 base32 characters | 004 | M1 |
| `lcp-auth/` | LCP Noise XX handshake with fixed keys and prologue, refused cases and user token cases (ADR 0027) | 005 | M1 |

Format of one vector:

```json
{ "name": "crc32c-123456789", "input_hex": "313233343536373839", "expected": "e3069283" }
```

Vectors are generated once by the C# reference implementation, reviewed, and then frozen; a change needs a spec update.
