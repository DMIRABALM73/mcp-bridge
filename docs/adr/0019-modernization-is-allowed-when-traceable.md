# ADR 0019: Modernizing code, copied code included, is allowed when each change is traceable

Status: Accepted · Date: 2026-11-30 · Source: David, 2026-11-30 · Supersedes the "keep the difference from upstream small" reason in [ADR 0015](0015-vendor-and-retarget-noise-net-to-net10.md); the rest of ADR 0015 stands

## Context

The C# code is expected to meet .NET 10 and C# 14 standards and to support IPv6. The copied Noise library breaks the .NET naming guidelines, for example in all five of its interfaces. The rule that differences from upstream stay small had been read as forbidding the fix. Because the constitution outranks ADRs, specs and plans, that reading blocked every later change.

This was a chain, not a single bad rule: the naming standard, then the small-difference rule applied to the copy, then a result that made the naming standard impossible to meet. Both ends are constitution principles of equal rank, so precedence could not settle it. The rule in the middle needed a bounded exception.

## Decision

The owner ruled that the reading was wrong. Modernizing the code base does not break the vendoring rules when each change states why it is needed, where it applies, how it was done, and refers to the original code.

Constitution 2.7.0 records it: the change record and the .NET 10 and C# 14 floor in Principle XII, traceability in place of small differences in Principle XIII, the comment forms it needs in Principles X and XI, and the folder forms the layout changes need in Principle V. The exception relaxes no security rule.

## Consequences

- A copied file keeps its origin and licence notice, and also says what changed from the original.
- The reason ADR 0015 gave for leaving nullable reference types off in the copied projects no longer blocks enabling them. This ADR does not enable them.
- Re-merging with upstream depends on the change record more than on a short diff. That costs more if upstream revives.
- Behaviour changes in copied cryptographic code still need a test, an entry in the compliance register and an updated security notice.
- Specs and plans treat this as settled. Reopening it needs a new ADR that supersedes this one.
