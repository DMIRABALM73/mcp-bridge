# Threat model

## Security review: CVE and OWASP cases

The design was checked against the OWASP API Security Top 10 (2023), the OWASP Top 10 for LLM Applications (2025), and CVE classes that hit gRPC, HTTP/2 and Protobuf stacks. CVE ids below are from memory and should be checked against current advisories before release.

| Case | Risk to this protocol | Mitigation in the spec |
|---|---|---|
| API2 Broken Authentication | Stolen or replayed API key | Asymmetric API key signs the final Noise handshake hash; no shared secrets stored; no bearer keys |
| API2 Broken Authentication, identity proofs | A proof reflected to its sender, one key passing two factors, or a signature accepted without a private key | The signed input names the leg, the signer's role and the factor; the two keys differ; strict Ed25519 verification and no low-order keys ([ADR 0030](../adr/0030-node-identity-after-the-noise-handshake.md)); RSA keys held to a size and exponent range before any signature is verified ([ADR 0032](../adr/0032-rsa-keys-have-size-and-exponent-limits.md)). Designed, not built |
| API1 / API5 Broken object or function authorization | An EMCPC opens a session to an endpoint it should not reach | `allowed_clients` per endpoint, checked by the bridge *and* again by the LMCPC |
| API4 Unrestricted resource consumption; LLM10 Unbounded consumption | Floods of sessions, huge messages, long model runs | Configurable limits, per-node rate limit, decompressed-size and ratio caps, per-stream credit |
| API7 SSRF | An LC adapter is tricked into calling internal URLs | LC calls only the engine URLs in its own config; no URL comes from the payload; loopback or private-network addresses unless a connection opts in, never cloud metadata, no plain HTTP beyond the local network outside development, checked at connect time, with no redirects (ADR 0017) |
| API8 Security misconfiguration | Trust warnings clicked through, insecure flags left on | Warnings need an operator decision and are logged; insecure flags print a warning on every start |
| Man in the middle, including a curious bridge | Reading or changing MCP traffic | Noise XX on every hop and end to end, certificates pinned; the bridge sees aliases and sizes only |
| Session hijack ("connection mending") | Taking over a session after an IP change | Sealed `Resume` under the session's Noise keys; the bridge holds no session state to steal |
| Replay and reorder | Re-sending an old tool call or reordering chunks | Noise nonce counters; message and chunk ids re-checked inside the sealed header |
| Compression oracles (CRIME, BREACH) | Guessing secrets from compressed length | Compression off by default for all sealed payloads; padding when enabled |
| Decompression bombs | Memory exhaustion | Size and ratio caps checked while decompressing |
| HTTP/2 Rapid Reset (CVE-2023-44487) and CONTINUATION floods (2024) | Denial of service on gRPC listeners | Patched runtimes only (.NET and Node security releases), a cap on concurrent streams and resets per second |
| Protobuf parser DoS (for example CVE-2022-3171 in protobuf-java) | Crafted nested messages exhaust CPU or memory | `max_frame_bytes` checked before parsing, recursion limit, current Google.Protobuf and protobuf-es versions |
| LLM01 Prompt injection; LLM06 Excessive agency | Tool output or remote text steers a local model into calling tools | Out of the bridge's reach by design; the LMCPC enforces a per-endpoint tool allowlist and can require user confirmation for marked tools |
| LLM02 Sensitive information disclosure | Prompts or outputs leak through the relay | E2E encryption; the bridge logs metadata only, never payloads |
| Downgrade | Forcing a weaker cipher or version | One fixed Noise protocol name. Features travel encrypted and authenticated by Noise, on a stream whose identity the signatures bind to that handshake; the signatures do not cover them |


## Re-check each release

- Verify every CVE id above against current advisories (they were written from memory).
- Re-run `pnpm audit` and `dotnet list package --vulnerable` and record the result in the release notes.
- Confirm each deployed LLM engine is current. One example of the risk is CVE-2024-37032, in the reference engine named in the [reference deployment](../reference/host-llm-engine-client.md).
