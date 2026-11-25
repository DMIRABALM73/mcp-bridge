---
description: Create a feature spec from a description
argument-hint: "<feature description>"
agent: agent
---

Create a new feature spec for: $ARGUMENTS

1. Run `scripts/new-feature.sh "<short-name>"` (or `scripts/new-feature.ps1 -Name <short-name>` on Windows). It picks the next number and copies the templates into `specs/NNN-short-name/`.
2. Fill `spec.md` from `.specify/templates/spec-template.md`:
   - user stories with priorities (P1 first) and Given / When / Then acceptance scenarios;
   - functional requirements `FR-NNN-01...`, testable, RFC 2119 words;
   - edge cases, key entities, success criteria with numbers;
   - the protocol sections this feature implements, linked to `docs/protocol/mcpbridge-protocol-v0.3.md`.
3. Do not name classes, libraries or files in `spec.md`; that belongs in the plan.
4. Mark each guess **[ASSUMPTION]** and add it to Open questions. At most three `[NEEDS CLARIFICATION]` marks; prefer a reasonable default.
5. Check the spec against `.specify/memory/constitution.md` and report the folder created.
