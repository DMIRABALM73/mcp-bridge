---
applyTo: "src/node/**,**/*.ts"
---

# Node / TypeScript code

- Node 22, ESM only, TypeScript strict. pnpm workspace in `src/node`.
- Packages: `@mcpbridge/protocol` (generated from the proto), `@mcpbridge/core` (domain + application, mirroring the C# contexts), `@mcpbridge/emcpc` (client transport and `BridgeAdmin` commands), `@mcpbridge/bridge` (bridge role, WebSocket listener, worker thread), `@mcpbridge/lmcpc` (local connector + minimal local UI), `@mcpbridge/lc-llm-engine` (engine adapter, spec 008; client compatibility comes from engine plugins, ADR 0018).
- Vendored (`vendor/*`, workspace-globbed alongside `packages/*`; last resort only, Constitution XIII): `@mcpbridge/vendor-noise` (hand-written `Noise_XX_25519_ChaChaPoly_SHA256` state machine over `@noble/curves`/`@noble/ciphers`/`@noble/hashes`, ADR 0016 — no npm package exposed the raw primitives this project needs). See `vendor/README.md`.
- Inside `core/src`: `domain/<context>/<feature>/`, `application/<context>/<feature>/`. Inside a role package: `src/infrastructure/...` and `src/host/...`. Same contexts and feature names as C#.
- Domain code has no Node imports (`node:*`), no I/O and no clock reads.
- Native modules must have a pure-JS or `node:` fallback (shared hosts may block them): `node:sqlite` for `better-sqlite3`, a JS CRC-32C for `@node-rs/crc32`.
- In-process bridge on a site: keys load only inside the bridge `worker_thread`; the site talks to it only through the MCP `Transport` interface.
- Tests: Vitest, beside the source under `test/` with the same path.
