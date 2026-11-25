# ADR 0012: Spec-driven layout mirrored for Claude Code and GitHub Copilot

Status: Accepted · Date: 2026-11-25 · Source: David, 2026-11-25

## Decision

Specs live once in `specs/` and `.specify/`. Claude Code reads `CLAUDE.md` and `.claude/commands|agents`; Copilot reads `.github/copilot-instructions.md`, `.github/prompts`, `.github/agents`, `.github/instructions`. Bodies are identical and checked in CI by `scripts/check-agent-mirror.mjs`.

## Consequences

- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
- See the protocol text in [docs/protocol](../protocol/mcpbridge-protocol-v0.3.md) for the normative detail.
