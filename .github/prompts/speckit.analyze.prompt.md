---
description: Check spec, plan and tasks for consistency
argument-hint: "[feature folder]"
agent: agent
---

Analyse $ARGUMENTS read-only. Do not edit files.

Report, in a table with severity (CRITICAL, HIGH, MEDIUM, LOW):
- requirements with no task, and tasks with no requirement;
- conflicts with the constitution, an ADR or `docs/protocol/`;
- layer or context violations in the plan (Domain depending on Infrastructure, one context using another's internals);
- C# and TypeScript plans that diverge on the wire or on feature names;
- terms used inconsistently with the glossary;
- missing test vectors for wire changes.
End with the three most important fixes.
