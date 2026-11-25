---
description: Create or update the project constitution
argument-hint: "[principle changes]"
agent: agent
---

Update `.specify/memory/constitution.md` with: $ARGUMENTS

1. Read the current constitution and `docs/adr/`.
2. Apply the requested change. Keep each principle short, testable and phrased with MUST / SHOULD.
3. Bump the version at the bottom (MAJOR when a principle is removed or reversed, MINOR when one is added, PATCH for wording) and set the amended date.
4. List every spec, plan, template or agent file that now conflicts, and update them in the same change, including both mirrors (`.claude/` and `.github/`).
5. Report the version change and the files touched.
