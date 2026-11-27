---
applyTo: "specs/**,.specify/**,docs/**"
---

# Writing specs

- One folder per feature: `specs/NNN-short-name/` with `spec.md`, `plan.md`, `tasks.md`, and where needed `data-model.md`, `contracts/`, `checklists/`.
- Start from `.specify/templates/`. Keep the section headings; delete only the guidance text.
- `spec.md` says what and why, for an operator or integrator. No class names there. Write about the class (shared host, LLM engine), not a product; products are labelled reference examples only (Constitution XIV). Requirements are testable and use RFC 2119 words.
- `plan.md` maps requirements to bounded contexts, layers, projects and folders for both stacks.
- `tasks.md` is ordered; `[P]` marks tasks that can run in parallel (different files, no dependency). Each task names the file it changes.
- The protocol text in `docs/protocol/` is normative. A feature spec may narrow it but never contradict it; if it must, update the protocol doc and add an ADR in the same change.
