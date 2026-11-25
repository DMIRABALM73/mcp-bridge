---
description: Implement tasks from tasks.md
argument-hint: "[feature folder] [task ids]"
agent: agent
---

Implement $ARGUMENTS.

1. Read `tasks.md`, `plan.md`, `data-model.md`, `contracts/` and the nested guide for the stack (`src/dotnet/CLAUDE.md` or `src/node/CLAUDE.md`).
2. Work task by task in order, respecting `[P]` only for independent files. Write the test first and see it fail.
3. Keep to the folder named in the task: `<Layer>/<Context>/<Feature>/`.
4. After each task: build, run the affected tests, tick the box in `tasks.md`.
5. Wire changes: regenerate both stacks and update `testvectors/` in the same change.
6. Stop and report if a task needs a decision the spec does not make.
