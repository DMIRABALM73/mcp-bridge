---
description: Write the technical plan for a feature
argument-hint: "[feature folder] [tech notes]"
agent: agent
---

Write `plan.md` for $ARGUMENTS using `.specify/templates/plan-template.md`.

1. Read `spec.md`, the constitution, `docs/architecture/context-map.md`, `docs/architecture/layering.md` and the ADRs.
2. Constitution check: list each principle and whether the plan complies. Stop and report if one fails.
3. Map every FR to a bounded context, a layer, a project and a `<Context>/<Feature>/` folder, for C# and for TypeScript.
4. Write `data-model.md` for new aggregates, entities, value objects and their invariants, and `contracts/` for wire or API changes (proto excerpts, TypeScript signatures, admin calls).
5. Note research items (library choices, host limits) in a Research section with the decision and why.
6. Do not write code.
