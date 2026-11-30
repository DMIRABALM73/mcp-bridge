# C# standards: review and change guide

Status: **Proposal** · Date: 2026-11-30 · Branch reviewed: `upgrade-dotnet-11` at local merge commit `65ed3b2`, which combines the local and remote work and has not been pushed · Scope: first-party C# in `src/dotnet/` and `tests/dotnet/`. Vendored code was reviewed only for what this branch changed (section 2). Of the remote commits, section 3 reviews the socket change (B-6). The Node stack was not reviewed.

This guide changes no code. Under Constitution I, the work starts as a feature folder (suggested: `specs/011-csharp-standards/`) once the decisions in section 9 are made.

## 1. Summary

The language level is mostly modern. The code already uses file-scoped namespaces, primary constructors, collection expressions, generated regular expressions and nullable reference types. The gaps are in the framework configuration, file and folder layout, enforcement and a few behaviours.

| Check (`net10.0`, SDK 11.0.100) | Result |
|---|---|
| `dotnet build McpBridge.DotNet.slnx --no-incremental` | 0 errors, 9 warnings, all in vendored code |
| `dotnet test McpBridge.DotNet.slnx` | 285 passed, 2 skipped, 0 failed |
| `dotnet format whitespace --verify-no-changes`, vendor excluded | 0 findings |
| `dotnet format style --verify-no-changes --severity info`, vendor excluded | 13 suggestions (IDE0290, IDE0301, IDE0305, IDE0007) |
| Build with `EnforceCodeStyleInBuild=true` and `AnalysisLevel=latest-all`, vendor excluded | 76 `CA` warnings, no `IDE` warnings |
| Namespace matches folder | No mismatches |
| Files with more than one top-level type | 25 |

IDE0005 (unused `using`) is not reliably checked during a build unless XML documentation generation is on, so the strict build does not prove it. The format check reported no IDE0005 findings.

An export of the merge commit limited to SDK 10.0.402 gives the same build and test results. CI has not run on the merge commit.

Order of work: project files and vendored code (section 2), behaviour (section 3), enforcement (section 4), layout (section 5), code (section 6).

## 2. Target framework and vendored code

All 17 projects target `net10.0`, as ADR 0011 requires.

### Vendored Noise source: restored

The commit `a297dab` had rewritten the vendored Noise source, renamed public types, changed native interop and left the change notices false. Commit `7483578` restores `src/dotnet/vendor/` as it was at `70cb2c5`. The earlier `Rekey()` fix is still in place, and the `15.0` language settings that broke the SDK 10 build are gone.

The restore also removed the `libsodium` error checks that `a297dab` had added. Commit `48caf04` adds them back as a separate, small change (FR-001-13, task T001-028): each changed line is marked, low-order keys are tested on both sides of the boundary, and an ignored result (CA1806) is now a build error. The records are in ADR 0015, the compliance register, the security notice and `vendor/README.md`. Rejecting low-order keys is an open question in spec 001 until confirmed. The matching Node test is task T001-029.

### Project files

| Id | Finding |
|---|---|
| F-1 | Commit `a066217` repeats `<TargetFramework>net10.0</TargetFramework>`, already set in `Directory.Build.props`, in the project files outside the vendored folder. |
| F-2 | It also makes `McpBridge.Application` reference the full `Microsoft.Extensions.DependencyInjection` package, although it only needs `IServiceCollection`. The Application layer gains the container implementation (Constitution XI). |
| F-3 | It adds byte order marks to 12 project and property files, while `.editorconfig` sets `charset = utf-8`. |
| F-4 | `LangVersion` is `latest` in `Directory.Build.props`. The compiler used then depends on the installed SDK, and the C# language versioning guidance advises against it. |
| F-5 | `session-state/` and `.github/upgrades/` are tracked upgrade-tool output that still describes `net11.0` targets the projects no longer have. Remove both before the repository goes public. |

**Fix F-1 to F-3 by reverting `a066217`.** It holds only those edits. On a throwaway clone of the merged branch, the revert applied cleanly to 16 files. That result, limited to SDK 10.0.402, built with no errors and the same 9 warnings, and all tests passed.

```sh
git revert a066217
```

For F-4, remove the `<LangVersion>` element, so that the target framework selects C# 14. This was tried with an earlier state of the first-party projects, not with the current one.

## 3. Behaviour defects

These are not style issues. Fix them before moving files, each with tests on both sides of the boundary (Constitution VII). B-1, B-2 and B-6 were checked with throwaway programs; B-3 to B-5 come from reading the code.

| Id | Where | Problem | Proposed fix |
|---|---|---|---|
| B-1 | `McpMessageClassifier.Classify` | A JSON array throws `InvalidOperationException`, and invalid JSON throws `JsonReaderException`. `"id": null` with a method is classified as a `Request` with an empty id. Text after the first JSON value is accepted. | Return `Result<McpClassification>`. Reject non-object roots and trailing data. Settle `"id": null` and batches against spec 005. |
| B-2 | `ApprovePrefixHandler` | It is not registered. Its `TimeSpan` argument cannot come from the container, and `IAuditLog` has no implementation. Nothing calls it through a host yet. | Pass the lifetime through typed options. Register the handler when an `IAuditLog` exists. Add a test that builds each host's container with `ValidateOnBuild`. |
| B-3 | `ApprovePrefixHandler`, `InMemoryIpApprovalRepository` | The approval is saved before the audit entry is written, so an audit failure leaves a decision with no entry (Constitution IV). `SaveAsync` clears domain events that nothing dispatched, and the context map says audit facts travel as events. | Make the save and the audit write one unit, and dispatch events before clearing them. Spec this with 006 and 007. |
| B-4 | `SqliteMigrator` | It runs every script each time, ignores `schema_version` and uses no transaction. Script 0001 can safely run again, but a later `ALTER TABLE` would fail on the second start. Nothing calls or tests it. | Skip applied versions, apply each script in a transaction, and test a second run. |
| B-5 | Bridge and connector hosts | The `McpBridge` section of `appsettings.json` is never bound. Editing limits there has no effect, and the bridge hard-codes its frame size and stream count. | Bind validated options (`ValidateOnStart`) using `TransportLimits.Validate`, or remove the unused keys. Keep the connector's loopback binding fixed in code. |
| B-6 | `GuardedEngineHttpHandler.Create`, changed in `22e3049` | The socket is now created as explicit `InterNetworkV6` with `DualMode`. Where .NET supports IPv6, the earlier two-argument constructor already created exactly that. With `DOTNET_SYSTEM_NET_DISABLEIPV6=1`, the earlier constructor created an IPv4 socket, but the new one still uses IPv6, so the fallback and that setting are lost. On an operating system without IPv6, every engine connection, including IPv4 ones, is expected to fail. This last point is inferred: no such system was tested. The address checks of ADR 0017 run before the socket is created and did not change, and the merged handler connected to both IPv4 and IPv6 loopback. | Go back to `new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true }`. If the change answered a tool or review finding, record why before reverting it. |

## 4. Enforcement

The rules exist but the build does not enforce them: `EnforceCodeStyleInBuild` and `TreatWarningsAsErrors` are both `false`, although `src/dotnet/CLAUDE.md` says warnings are errors. The runs in section 1 show no default build warnings outside vendored code and no `IDE` warnings with style enforcement on, so this is cheap to turn on now.

### `Directory.Build.props`

```xml
<AnalysisLevel>latest-recommended</AnalysisLevel>
<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
<TreatWarningsAsErrors>true</TreatWarningsAsErrors>
<!-- Needed for IDE0005 during build. CS1591 is off because Constitution X does not require every member to be documented. -->
<GenerateDocumentationFile>true</GenerateDocumentationFile>
<NoWarn>$(NoWarn);CS1591</NoWarn>
```

Turning on documentation generation can surface new XML comment warnings; fix them in the same change. The vendored projects set `EnforceCodeStyleInBuild` and `TreatWarningsAsErrors` to `false`, and say so in their header comments.

### `.editorconfig`, added under `[*.{cs,csx}]`

The file has no naming rules today. These follow the .NET naming guidelines and the C# coding conventions, and match what the code mostly does already. They have not been tried against the code. The collection expression rule will fail the build until the related suggestions in C-10 are applied, so apply those in the same change.

```ini
dotnet_naming_rule.interfaces.symbols = interfaces
dotnet_naming_rule.interfaces.style = i_prefix
dotnet_naming_rule.interfaces.severity = warning
dotnet_naming_symbols.interfaces.applicable_kinds = interface
dotnet_naming_style.i_prefix.required_prefix = I
dotnet_naming_style.i_prefix.capitalization = pascal_case

# Constants and static readonly fields. These two rules must stay above the private field rule.
dotnet_naming_rule.constants.symbols = constants
dotnet_naming_rule.constants.style = pascal
dotnet_naming_rule.constants.severity = warning
dotnet_naming_symbols.constants.applicable_kinds = field
dotnet_naming_symbols.constants.required_modifiers = const

dotnet_naming_rule.static_readonly.symbols = static_readonly
dotnet_naming_rule.static_readonly.style = pascal
dotnet_naming_rule.static_readonly.severity = warning
dotnet_naming_symbols.static_readonly.applicable_kinds = field
dotnet_naming_symbols.static_readonly.required_modifiers = static,readonly

dotnet_naming_rule.private_fields.symbols = private_fields
dotnet_naming_rule.private_fields.style = underscore_camel
dotnet_naming_rule.private_fields.severity = warning
dotnet_naming_symbols.private_fields.applicable_kinds = field
dotnet_naming_symbols.private_fields.applicable_accessibilities = private

dotnet_naming_style.pascal.capitalization = pascal_case
dotnet_naming_style.underscore_camel.required_prefix = _
dotnet_naming_style.underscore_camel.capitalization = camel_case

csharp_using_directive_placement = outside_namespace:warning
dotnet_style_prefer_collection_expression = when_types_loosely_match:warning
dotnet_diagnostic.IDE0130.severity = warning
```

### Analyzer level

Keep `latest-recommended`. Do **not** switch to `latest-all`: many of its 76 warnings conflict with this project's rules. Decide these rules one by one.

| Rule (count) | Proposal | Reason |
|---|---|---|
| CA1062 (19) | Leave off | Nullable annotations are the contract (Constitution XI). Untrusted data still needs validation. |
| CA2007 (14) | Leave off | These hosts have no synchronization context. |
| CA1034 (8), CA1812 (5), CA1515 (3) | Leave off | They flag the nested event catalogue, DTOs created by the serializer and host or test types. |
| CA1724 (5) | Fix the `DependencyInjection` clash; judge the others one by one | See section 5. |
| CA1819 (3) | Turn on and fix | Public arrays can be changed by callers. |
| CA2000 (3) | Review each | Possible undisposed objects. All 3 are in test code. |
| Remaining (16) | Leave off unless a review shows a defect | Mostly API design advice for published libraries. |

### Architecture tests

| Gap | Add |
|---|---|
| The context isolation list has 18 pairs. `Channel -> Messaging` is allowed on purpose, but `Endpoints -> Messaging` is missing with no reason given. | Add the pair. |
| Only Domain contexts are checked. | Check Application and Infrastructure. Allow use of another context's `Ports`. |
| Nothing blocks generic folders. | Fail on `Abstractions`, `Common`, `Utils`, `Helpers` or `Misc` outside `SharedKernel`. |
| Nothing checks one type per file (if decision D-2 is accepted). | Add a source scan like `VendorOriginTests`. |

## 5. Files and folders

### Layout

| Id | Today | Problem | Proposed |
|---|---|---|---|
| L-1 | `Application/Abstractions/` | A generic folder with no context or feature (Constitution V). `IQueryHandler.cs` also holds `IQuery`. | `SharedKernel/Cqrs/`, one file per type, including `Unit.cs`. |
| L-2 | `DependencyInjection.cs` at the Application and Infrastructure roots | The path shows no context, and the name clashes with a framework namespace. | `ApplicationServiceCollectionExtensions.cs` and `InfrastructureServiceCollectionExtensions.cs`. Amend `layering.md` and Constitution V to allow one composition file at each layer root. |
| L-3 | `Application/Endpoints/EnginePlugins/Ports/` | `layering.md` says `Application/<Context>/Ports/`. | `Application/Endpoints/Ports/`. |
| L-4 | `EngineStreamFraming.cs` | Three types in one file. | `EngineStreamFraming.cs`, `EngineRequest.cs`, `EnginePlan.cs`. |
| L-5 | `ListPending/ListPendingQuery.cs` | Holds the query, handler and DTO. `layering.md` names a separate handler file. | `ListPendingQuery.cs`, `ListPendingHandler.cs`, `PendingIpItem.cs`. |
| L-6 | `ListPending/IIdGenerator.cs` | No references, and unrelated to listing. | Delete (Constitution XI). Bring it back with the feature that needs it. |
| L-7 | `Infrastructure/Crypto/Noise/INoiseHandshake.cs` | No implementation or references. The namespace segment `Noise` can hide the vendored `Noise` namespace. | Delete until T001-006. Then use `Crypto/Handshake/` and update `layering.md`. |
| L-8 | `SharedKernel/Encoding/` | The namespace can hide the `System.Text.Encoding` type inside `McpBridge.SharedKernel`. | `SharedKernel/Identifiers/`. |
| L-9 | `EngineJsonReader.cs` | Reads both plugin specs and engine connections. | `EnginePlugins/EnginePluginSpecReader.cs` and `EngineConnections/EngineConnectionReader.cs`. |
| L-10 | `LocalClient.LlmEngine/Program.cs` | The host holds startup logic and has no `Features/` folder. | Move it to `Features/EngineAdapter/`. Keep `Program.cs` for composition. Do the same for the argument handling in `Client.Host`, under `Features/StdioBinding/`. |
| L-11 | `LocalUiEndpoints.cs` | HTML is inside a C# string, although `layering.md` expects static files. The status reply is an untyped object. | Move the page to `wwwroot/`, add a response record and use `TypedResults`. Keep the end-to-end connector tests passing. |
| L-12 | `OperatorId` in the `Operations` context | `Trust` passes operator ids as `string`, because it must not use another context's types. | Move `OperatorId` to `SharedKernel/Identity/`. |

### One type per file

**Proposed rule:** one top-level type per file, named after the type. The exception is a generic and non-generic pair with one name, such as `Result` and `Result<T>`. Nested private DTOs stay nested. The C# coding conventions do not require this; the `layering.md` example (separate `ApiKeyId.cs` and `ApiKeyScope.cs`) implies it, so it needs decision D-2.

Files to split (24; `Result.cs` falls under the exception):

| Project | Files |
|---|---|
| Application | `ICommand`, `IQueryHandler`, `EngineStreamFraming`, `IEnginePlugin`, `McpMessageClassifier`, `ListPendingQuery` |
| Domain | `BridgedSession`, `DispatchPolicy`, `EngineConnection`, `EnginePluginSpec`, `Endpoint`, `ChunkPlan`, `LemKind`, `AdminOperator`, `ApiKey`, `CertificateFacts`, `TrustLevel`, `IpApproval`, `IpApprovalEvents`, `IpPrefix`, `PendingGate` |
| SharedKernel | `ErrorActions`, `NodeId`, `IClock` |

### Tests that do not mirror the source (`src/dotnet/CLAUDE.md`)

| Today | Proposed |
|---|---|
| `Application.Tests/Messaging/Lem/McpMessageClassifierTests.cs` | Under `Messaging/Lem/MapMcpMessage/` |
| `Application.Tests/Trust/IpApprovals/ApprovePrefixHandlerTests.cs` | Under `Trust/IpApprovals/ApprovePrefix/` |
| `Infrastructure.Tests` covers Domain types such as `EngineAddressPolicy` and `EnginePluginSpec` | Move tests that use only Domain types to the same path in `Domain.Tests` |
| `ChunkingTests` | `ChunkPlanTests`, `LemReassemblyTests` |
| `OperatorTests` | `AdminOperatorTests` |
| Pending gate cases inside `IpApprovalTests` | `PendingGateTests` |

## 6. Code

### Comments (Constitution X: no task ids, tickets or reviewers)

| File | Remove |
|---|---|
| `IEnginePlugin.cs` | Task id |
| `BridgeChannelGrpcService.cs` | Task ids |
| `LocalUiEndpoints.cs` | User story and milestone notes |
| `Connector.Host/Program.cs` | Milestone note |
| `DispatchPolicy.cs` | Person and date; keep the rule |
| `INoiseHandshake.cs` | Task id and milestone note (the file goes under L-7) |
| `Infrastructure/DependencyInjection.cs` | Task id |
| `InMemoryIpApprovalRepository.cs` | Task id |

Task ids also appear in console and exception messages in the unfinished hosts. Replace them with plain "not implemented yet" text. In `IpPrefix.cs`, drop XML comments that only repeat the signature, and the comment above `return` that describes the line before it.

### Framework features in place of custom code (Constitution XII)

| Id | Change | Note |
|---|---|---|
| C-1 | `Crc32C` to use `System.Numerics.BitOperations.Crc32C` instead of its lookup table | The framework method is the Castagnoli CRC. Keep the initial and final inversion. A byte-by-byte version matched the current code on 10,000 random inputs. Keep the shared test vectors. |
| C-2 | Replace `IClock` and `SystemClock` with `TimeProvider` | The built-in clock abstraction since .NET 8. Domain code already takes `now` as a parameter. Needs decision D-3 and updates to the documents that name `IClock`. |
| C-3 | `ErrorActions.Table` to a `FrozenDictionary` | The current dictionary can be cast back and changed. Each entry also repeats its code. Other fixed lookup tables can follow. |

### Types and design

| Id | Change |
|---|---|
| C-4 | `ApiKey.PublicKey`, `AdminOperator.SigningPublicKey` and `AuditEntry.Signature`: expose `ReadOnlyMemory<byte>` over a private copy. `AdminOperator` keeps the caller's array today, and `AuditEntry` equality compares the array reference. |
| C-5 | `TrustPolicy` has only static members: make it a `static class`. |
| C-6 | Replace repeated error code strings such as `"engine.limit"` with constants. `JsonHttpEnginePlugin` branches on that string. |
| C-7 | Name the retry limit in `DispatchPolicy.OnInterrupted`. Define the pending limits once; `PendingGate` and `TransportLimits` both state 4 and 256. |
| C-8 | `IpPrefix.FromAddress`: return the error from the `switch` instead of using `(IpFamily)0` as a marker. |
| C-9 | For types with no references (`ErrorActions`, `LogEventName`, `NodeRole`, `DeploymentId`, `TrustProfile`, `LemEnvelope`), link each to an open task or delete it. If `ErrorActions` is deleted, C-3 does not apply to it. |
| C-10 | Apply the 13 style suggestions. Treat the primary constructor ones (IDE0290) as optional where an ordinary constructor reads better. |
| C-11 | In test fakes, replace public fields with properties and match the interface parameter name `cancellationToken`. |

### Long methods

No named standard in Constitution XII sets a length limit, so the 40-line threshold used to find these is **[ASSUMPTION]**. It selects candidates; it is not a rule to enforce.

| Method | Lines (approx.) | Suggested split |
|---|---|---|
| `JsonHttpEnginePlugin.CreatePlan` | 86 | Check arguments, read options, build the body |
| `TrustPolicy.Evaluate` | 71 | Reject reasons, warn reasons, pin rating |
| `EnginePluginSpec.Validate` | 53 | Check operations, check parameters |
| `EngineJsonReader.ReadSpec` | 45 | Map operations, map parameters |
| `EnginePluginSpec.ResolveParameters` | 44 | Check requested values, merge values |
| `JsonHttpEnginePlugin.ReadReply` | 41 | Map one result field |

`TrustPolicy` and the engine plugin code are security-relevant. Before splitting them, confirm that tests cover both sides of each rule, and do not change behaviour in the same commit.

## 7. Delivery plan

One pull request per phase. Do not mix file moves with behaviour changes.

| Phase | Content | Done when |
|---|---|---|
| 0 | Section 2 project files | The framework is set in one place, the build passes with only the .NET 10 SDK and CI passes |
| 1 | Section 3 | Each defect has a failing test first, then a fix |
| 2 | Section 4, build settings and `.editorconfig`, plus the code fixes the new rules require. Turn on CA1819 with C-4 and each new architecture test in the phase that makes it pass. | The build passes with warnings as errors |
| 3 | Section 5, moves and splits only | Test results are unchanged, the new architecture tests pass and history follows the moved files |
| 4 | Section 6 | Tests and shared test vectors pass |

B-3 needs design work in specs 006 and 007. It should not hold up phases 2 to 4.

Every phase also:

- Runs `dotnet build McpBridge.DotNet.slnx` and `dotnet test McpBridge.DotNet.slnx`.
- Updates `docs/architecture/layering.md` when paths change.
- Changes `src/dotnet/CLAUDE.md` and `.github/instructions/dotnet.instructions.md` together, then runs `node scripts/check-agent-mirror.mjs`.
- Checks the Node stack when a feature or folder name changes (Constitution VI).

## 8. Checklist for new C# code

- [ ] The path is `<Context>/<Feature>/`, `<Context>/Ports/`, a technical folder listed in `layering.md`, or `Features/<Feature>/` in a host.
- [ ] The namespace matches the folder, and the file is named after its type.
- [ ] Business failures return `Result`. Exceptions mean a programming error or an infrastructure failure.
- [ ] Untrusted input cannot cause an unplanned exception.
- [ ] Public types do not expose arrays or collections that callers can change.
- [ ] Comments explain a constraint, an invariant or a workaround, with no task ids or names.
- [ ] A framework type is used where one exists.
- [ ] No type or interface is added before something uses it.
- [ ] Tests use the same path as the source and cover both sides of each boundary.

## 9. Open decisions

| Id | Decision | Recommendation |
|---|---|---|
| D-1 | Keep rejecting low-order X25519 keys, which Noise rev 34 section 12.1 allows but discourages (spec 001, FR-001-13)? | Yes; the Node stack already rejects them |
| D-2 | Require one top-level type per file? | Yes, with the exception in section 5 |
| D-3 | Replace `IClock` with `TimeProvider`? | Yes |
| D-4 | Allow one composition file at each layer root (L-2)? | Yes, through `/speckit.constitution` |
| D-5 | Put the command and query interfaces in `SharedKernel/Cqrs/` (L-1)? **[ASSUMPTION]** that this meets Constitution V's "earns a `SharedKernel` type" | Yes |
