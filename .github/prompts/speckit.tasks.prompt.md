---
description: Break the plan into ordered tasks
argument-hint: "[feature folder]"
agent: agent
---

Generate `tasks.md` for $ARGUMENTS from `plan.md`, `data-model.md` and `contracts/`, using `.specify/templates/tasks-template.md`.

- Phases: Setup, Foundational (blocks everything), one phase per user story in priority order, Interop and hardening, Polish.
- Format: `- [ ] T<NNN>-<seq> [P] [US<n>] <verb> <what> in <file path>`.
- Tests come before the code they cover (domain tests, then handler tests, then vectors and interop).
- `[P]` only when tasks touch different files and have no dependency.
- Every FR is covered by at least one task; list any that are not.
- Tag each task with its milestone (M1-M4) where the protocol milestones place it.
