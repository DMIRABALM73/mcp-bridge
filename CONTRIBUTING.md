# Contributing

Thank you for helping. This page explains how work is done here and what a contribution must meet. Everyone taking part follows the [Code of Conduct](CODE_OF_CONDUCT.md).

## Licensing of contributions

By submitting a contribution, you agree that it is licensed under **both the Apache License 2.0 and the MIT License**, and that the project may distribute it under either.

The project is under Apache-2.0 today. A switch to MIT is under consideration ([License scope](docs/licensing/license-scope.md)); licensing every contribution under both keeps that switch possible without asking each contributor again. Apache-2.0 section 5 already covers contributions under Apache-2.0; this agreement adds MIT.

**Sign off every commit** (`git commit -s`). The sign-off line, `Signed-off-by: Your Name <your email>`, certifies the [Developer Certificate of Origin 1.1](https://developercertificate.org/): you wrote the contribution or otherwise have the right to submit it under these licenses. The name and email in the sign-off become public with the commit. GitHub's `noreply` address can be used. The sign-off address must match the commit's author address, and CI checks this on pull requests from forks.

You are responsible for everything you submit, including code produced with AI assistants or other tools. Submit only what you have the right to license this way, and do not paste code from sources whose license does not allow it.

### AI-assisted work

Parts of this repository were drafted or written with AI tools (AI coding assistants and chat models): code, tests, specifications, plans, decision records and documentation. A human maintainer reviews and accepts every change, and the whole repository stays under the license terms above.

Everyone who contributes MUST comply with this:

- **The same license applies, whatever the tool.** AI-assisted contributions are licensed exactly like hand-written ones: under both Apache-2.0 and MIT, with the sign-off above. The sign-off is yours; an AI tool cannot give it.
- **You answer for it.** Read, understand and test everything an AI tool produced before you submit it. Check that it does not reproduce third-party code or text whose license is incompatible, and that it contains no secrets or private data. If you cannot vouch for it, do not submit it.
- **Disclose it.** Tick the AI box in the pull request template, and name the tool when a substantial part of the change came from it. Where useful, add a `Co-Authored-By:` line to the commit message. Disclosure does not change who is responsible: you are.
- **The project's rules still bind the tool.** AI tools working in this repository follow [CLAUDE.md](CLAUDE.md) and its mirror, `.github/copilot-instructions.md`: spec first, the security rules, no vendor names, and no secrets.
- **Tool terms must allow it.** Use only tools whose terms let you license their output as above.

Contributions that do not follow these rules may be declined.

## Way of working

This repository is developed **spec first**. Every change starts from a feature folder under `specs/`, and code follows its plan and tasks. Read these first:

1. [Constitution](.specify/memory/constitution.md): principles that win over everything else.
2. [Protocol](docs/protocol/mcpbridge-protocol-v0.3.md): the normative protocol.
3. [Decision records](docs/adr/README.md): settled decisions. Reopening one needs a new ADR that supersedes it.
4. The feature's `spec.md`, `plan.md` and `tasks.md`.

### Steps

1. **Know the project stage** ([Constitution XV](.specify/memory/constitution.md)). The project is **before MVP**: any change, a breaking one included, is allowed when it is properly supported and justified; say why in the spec or a decision record and in the pull request. Opening an issue first is still the way to agree on a larger change before you spend work on it. **After MVP**, every change MUST start from a bug report or a feature improvement request, and name it. Do not report security problems in issues; follow [SECURITY.md](SECURITY.md).
2. **Fork** the repository and create a branch from `development`.
3. **Update the spec first** when behaviour changes: requirements (`FR-<feature>-NN`), plan and tasks (`T<feature>-NNN`). Mark guesses with **[ASSUMPTION]** and list them in the spec's Open questions.
4. **Write the tests with the code.** Test each edge case from both sides: the invalid input fails and the valid input next to it succeeds. C# and TypeScript must behave the same; shared cases go in `testvectors/`.
5. **Run the checks** below.
6. **Open a pull request against `development`** and fill in its template. Reference requirement and task ids in commit messages.

### Checks before a pull request

| Check | Command |
|---|---|
| .NET build and tests | `dotnet build McpBridge.DotNet.slnx` and `dotnet test McpBridge.DotNet.slnx` |
| Node build and tests | in `src/node`: `pnpm install`, `pnpm -r build`, `pnpm -r test` |
| Agent instruction mirror | `node scripts/check-agent-mirror.mjs` |
| Protocol changes | `buf lint` in `proto/`, and regenerate both stacks |

CI is disabled for now (since 2026-12-01), so nothing runs these for you: run them yourself before opening a pull request, and say in it which you ran. While it is disabled, the sign-off of pull requests from forks is not checked automatically either.

## Rules that are never relaxed

- Identity comes only from the Noise handshake. No bearer keys or shared-secret API keys.
- The bridge never decrypts, logs or rewrites payloads.
- **Never commit secrets:** private keys, API key secrets, tokens or `.env` content, including in tests, logs and fixtures.
- Engine connections follow the address rules in [ADR 0017](docs/adr/0017-engine-addresses-loopback-or-private-network.md). Model output is untrusted input.

The full list is in [CLAUDE.md](CLAUDE.md), which also guides AI coding agents.

## Code and documents

- Follow each language's established conventions: Microsoft's C# conventions with the repository's `.editorconfig`, and the TypeScript Handbook. Clear code wins over clever code.
- Keep the layering of the [architecture](docs/architecture/layering.md): bounded contexts, layers pointing inward, and `<Context>/<Feature>/` folders. Architecture tests enforce it.
- Name capabilities and technology stacks, never one vendor's product (Constitution XIV).
- Comments explain why, not what.

## Dependencies

Stable third-party libraries are used as published; we do not modify them. Before adding one, check its license:

| License | What to do |
|---|---|
| Permissive or public domain (MIT, BSD, ISC, Apache-2.0, CC0 and similar), or MPL-2.0 used unchanged | Allowed. Add it to [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) |
| LGPL, GPL, AGPL, source-available, proprietary or custom terms | Ask in an issue first. The project owner must approve |
| No license | Not allowed |
| A development tool that is only run, never shipped | Allowed; record it if it appears in a dependency file |

Copying third-party code into the repository is a last resort that needs an ADR, a permissive license kept beside the code, and an origin comment at the top of every file ([Constitution XIII](.specify/memory/constitution.md)).

## Reviews

The project owner reviews and merges pull requests. Reviews may ask for changes against the spec, tests, security rules or licensing. Be patient: this is a small project, and there is no guaranteed response time.
