---
description: Review a feature as Systems architect, CISO and Tech lead
argument-hint: "[feature folder]"
agent: agent
---

Review $ARGUMENTS in three passes, using the agents `systems-architect`, `ciso-reviewer` and `tech-lead`.

Write `review.md` in the feature folder with:
- a verdict (ready, ready with changes, not ready);
- one findings table per role: id (A#, C#, T#), finding, severity, proposed change, status (Open, Accepted, Done, Rejected);
- the changes you recommend applying, in order.
Check against the constitution, the protocol doc, OWASP API Top 10 2023, OWASP LLM Top 10 2025, and the CVE table in `docs/security/threat-model.md`.
