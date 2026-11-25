# MCP Cross-Connect Bridge constitution

These principles win over every spec, plan, task and code review. Change them only with `/speckit.constitution`, which bumps the version below.

## I. Spec first

Every feature starts as `specs/NNN-name/spec.md` and gets a `plan.md` and `tasks.md` before code. Code that implements nothing in a spec is not merged. The normative protocol is `docs/protocol/mcpbridge-protocol-v0.3.md`; a feature spec MAY narrow it and MUST NOT contradict it.

## II. Trust is cryptographic, never positional

A peer is accepted only when all three factors pass: certificate under the trust policy, proof of its asymmetric API key, and operator approval of its current IP prefix. Identity is proven inside `Noise_XX_25519_ChaChaPoly_SHA256` with the identity payload; TLS and IP addresses are never identity. Bearer and shared-secret keys MUST NOT be implemented.

## III. The bridge cannot read

Payloads are sealed end to end between EMCPC and LMCPC. The bridge role MUST NOT decrypt, log, store or rewrite them, in every deployment mode, including when it runs in the same process as an endpoint.

## IV. Humans decide, and every decision is signed

Approvals, trust warnings, key issue and revoke go through the one Admin interface, with MFA, roles (Auditor, Approver, Admin) and a signed audit entry. The production trust profile requires a typed fingerprint.

## V. Domain-driven boundaries

Code is split into bounded contexts `Trust`, `Channel`, `Messaging`, `Endpoints`, `Operations` over a small `SharedKernel`. Contexts talk through application interfaces or domain events, never through each other's storage or internals.

## VI. Layered-feature structure

Each context is layered `Domain` <- `Application` <- `Infrastructure` <- `Hosts`. Inside every layer, folders are `<Context>/<Feature>/`. Domain code has no I/O, no clock reads and no framework types. Architecture tests enforce this in both stacks.

## VII. One wire, two stacks

C# on .NET 10 is the main implementation; TypeScript on Node 22 is used for local receivers and Node-only hosts. Both are generated from the same `.proto` and MUST pass the shared `testvectors/` before an interop claim. Feature names and folder names match across stacks.

## VIII. Test first, fuzz the parsers

Domain rules get unit tests before code. Every wire change ships a vector. From M2, every parser is fuzzed (SharpFuzz, Jazzer.js). A failing architecture test blocks merge.

## IX. Observable without leaking

Every protocol event is logged (daily JSONL, 5 MB cap, HMAC chain) and kept long term in SQLite. Payloads, prompts and secrets are never logged by the bridge; endpoints log metadata unless an operator enables redacted payload logging locally.

## X. Honest about guesses

Anything not decided by David or the protocol is marked **[ASSUMPTION]** and listed in the spec's Open questions until confirmed.

---
Version 1.0.0 · Ratified 2026-11-25 · Last amended 2026-11-25
