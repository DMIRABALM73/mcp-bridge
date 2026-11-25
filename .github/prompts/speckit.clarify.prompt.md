---
description: Find and resolve underspecified parts of the current spec
argument-hint: "[feature folder]"
agent: agent
---

Clarify the spec in $ARGUMENTS (default: the most recently changed `specs/NNN-*`).

1. Scan `spec.md` for `[NEEDS CLARIFICATION]`, **[ASSUMPTION]**, vague words (fast, secure, large) and requirements with no acceptance test.
2. Ask at most five questions, one at a time, each with a recommended answer and two or three options.
3. Record each answer in a `## Clarifications` section with the date, then update the requirement it affects.
4. Do not touch `plan.md` or code.
