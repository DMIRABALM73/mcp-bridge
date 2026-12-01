# Feature spec: C# modernization to .NET 10 and C# 14 standards

Feature: `011-csharp-standards` · Status: Draft · Milestone: M1 (before the handshake wrapper) · Owner: David · Created: 2026-11-30
Bounded contexts: all · Protocol: [mcpbridge-protocol-v0.3](../../docs/protocol/mcpbridge-protocol-v0.3.md) · Decision: [ADR 0019](../../docs/adr/0019-modernization-is-allowed-when-traceable.md) · Review: [change guide](../../docs/architecture/csharp-standards-change-guide.md)

## Summary

The C# code, including the copied handshake library, is brought up to .NET 10 and C# 14 standards and the .NET naming guidelines, and the product supports IPv6. Every change can be traced: why it was needed, where it applies, how it was made, and what the original code was.

## Clarifications

### Session 2026-11-30

- Q: Require one top-level type per file? (change guide D-2) → A: Yes (FR-011-09).
- Q: Replace the project's own clock interface with the framework's built-in one? (D-3) → A: Yes (FR-011-10). Documents that name the old interface change in the same change as the code.
- Q: Rename the service registration files at the layer roots, and may such a file stay at a root? (D-4) → A: Yes, rename them. Constitution 2.7.0 allows one at each layer root.
- Q: Move the command and query interfaces to the shared kernel? (D-5) → A: Yes. This also confirms that they earn a shared kernel type (Constitution V).

## User stories

### US1 - A maintainer can trace every modernization (P1)

A maintainer or reviewer reads one record beside the changed code and sees, for each change, the reason, the places, the method and the original form.

**Independent test:** Pick any changed file in the copied library. Its header points to the record, and the record names the original commit, path and form.

### US2 - The copied handshake library follows the naming guidelines (P1)

An integrator writing the handshake wrapper uses types named as the .NET guidelines expect, and reads handshake results by name.

**Independent test:** The naming analyzers report nothing for the library, and the published vectors still match byte for byte.

### US3 - The product works over IPv4 and IPv6 (P2)

An operator runs the bridge and the connector on hosts that use IPv4, IPv6 or both.

**Independent test:** Listeners and engine connections accept both loopback families.

## Edge cases

- A change that looks equivalent but changes behaviour: it is rejected, or recorded as a behaviour change with a test.
- A modern language or framework form that the project's own checks cannot guard: it is adopted only if an equal guard exists.
- A host without IPv6: IPv4 keeps working.
- A small single-board computer on a local IoT network, running the connector or a local client, with IPv6 on or off.

## Functional requirements

| Id | Requirement |
|---|---|
| FR-011-01 | C# code MUST meet at least .NET 10 and C# 14 standards and the .NET naming guidelines. |
| FR-011-02 | A change record MUST state, for each modernization, why it is needed, where it applies, how it was made and the original code (commit, path and old form). A copied file that changed MUST point to the record. |
| FR-011-03 | A modernization MUST keep behaviour unless the record says it changes and a test proves the new behaviour. |
| FR-011-04 | The copied handshake library MUST pass its tests and published vectors both before and after, including the long hash tests that normal runs skip. |
| FR-011-05 | Interface names MUST start with `I` and generic type parameter names with `T`. |
| FR-011-06 | Public handshake results SHOULD be named types that callers can still take apart in one statement. [ASSUMPTION] |
| FR-011-07 | A modernization MUST NOT remove or weaken a security check, or the automated guard that keeps it in place. |
| FR-011-09 | Each file MUST hold one top-level type and be named after it. A generic and a non-generic type with one name MAY share a file, and private nested types MAY stay nested. |
| FR-011-10 | Code MUST learn the time through the framework's built-in clock abstraction, which tests can replace. |
| FR-011-08 | Listeners and engine connections MUST work over IPv4 and IPv6, and MUST keep working on a host without IPv6. Loopback-only listeners stay loopback only. |

## Key entities

- **Change record:** the list of modernizations for a feature or a copied component, each with why, where, how and original.

## Success criteria

| Id | Measure |
|---|---|
| SC-011-01 | The naming analyzers report 0 findings in the copied library. |
| SC-011-02 | All `net10.0` tests pass with only the .NET 10 SDK and `McpBridgeLtsOnly=true` (ADR 0026), including the two long hash tests when enabled. |
| SC-011-03 | 100% of changed copied files point to the change record. |

## Out of scope

- Fixing the security findings (`SEC-*`, `VSEC-*`) and behaviour defects (`B-*`) in the change guide. Each needs its own tasks and tests.
- Replacing hand-written cryptographic code (change guide decision D-7).
- The Node stack, except where a requirement names both stacks.

## Open questions

- [ASSUMPTION] A change repeated mechanically through many files is recorded once, with one before and after example and the list of files (Constitution XII).
- [ASSUMPTION] FR-011-06: named result types are wanted. The naming guidelines do not require them.
- [ASSUMPTION] Constitution 2.7.0's other folder forms (a ports folder, shared technical folders, static web files) are wanted. The registration file at a layer root is confirmed (D-4).
