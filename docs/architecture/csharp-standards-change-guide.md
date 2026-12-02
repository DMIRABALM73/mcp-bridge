# C# standards: review and change guide

Status: **In progress** · Date: 2026-11-30 · Branch: `upgrade-dotnet-11` at `19c1d1d`, plus uncommitted marker comments and phase 1 of [spec 011](../../specs/011-csharp-standards/spec.md): the copied Noise library is modernized · Scope: first-party C# in `src/dotnet/` and `tests/dotnet/`, and the encryption code (section 11). The vendored C# code was reviewed for what this branch changed, for encryption and for standards. Of the Node stack, only the vendored Noise code and the listener address were read.

The expected outcomes are IPv6 support and code at .NET 10 and C# 14 standards. Each pending point in first-party code carries a `TODO(<id>)` comment that matches a row here (section 13). The comments change no behaviour. Constitution 2.7.0 allows them as temporary markers: remove each one in the change that resolves it. The work is tracked in [spec 011](../../specs/011-csharp-standards/tasks.md); first-party phases are still open.

## 1. Summary

The language level is mostly modern. The code already uses file-scoped namespaces, primary constructors, collection expressions, generated regular expressions and nullable reference types. The gaps are in the framework configuration, file and folder layout, enforcement and a few behaviours.

| Check (`net10.0`, SDK 11.0.100) | Result |
|---|---|
| `dotnet build McpBridge.DotNet.slnx --no-incremental` | 0 errors, 5 warnings, all in vendored code |
| `dotnet test McpBridge.DotNet.slnx` | 285 passed, 2 skipped, 0 failed |
| `dotnet format whitespace --verify-no-changes`, vendor excluded | 2 findings in `TrustPolicyTests.cs`. Earlier versions of this guide said 0: that command failed on an option it does not accept. |
| `dotnet format style --verify-no-changes --severity info`, vendor excluded | 13 suggestions (IDE0290, IDE0301, IDE0305, IDE0007) |
| Build with `EnforceCodeStyleInBuild=true` and `AnalysisLevel=latest-all`, vendor excluded | 76 `CA` warnings, no `IDE` warnings |
| Namespace matches folder | No mismatches |
| Files with more than one top-level type | 25 |
| SDK 10.0.402 (C# 14) on a scratch copy, all style and analyzer rules on | 693 results, including style preferences and vendored code (section 12) |
| `dotnet list package --vulnerable --include-transitive` | No known vulnerable packages |

IDE0005 (unused `using`) is not reliably checked during a build unless XML documentation generation is on, so the strict build does not prove it. The format check reported no IDE0005 findings.

These results are from SDK 11 with the marker comments in place. CI was not run as part of this review.

Order of work: **encryption and trust findings first (section 11)**, then IPv6 (section 10), behaviour (section 3), enforcement (section 4), layout (section 5) and code (sections 6 and 12).

## 2. Target framework and vendored code

All 17 projects target `net10.0`, as ADR 0011 required at the time of the review. [ADR 0026](../adr/0026-target-net-11-and-keep-net-10-lts-and-csharp-14.md) has since added `net11.0`.

### Vendored Noise source: restored, then modernized

The commit `a297dab` had rewritten the vendored source and left the change notices false. Commit `7483578` restored it, and `48caf04` added the `libsodium` return checks back as a marked change (FR-001-13). Phase 1 of spec 011 then modernized it again, this time with a [record](../../src/dotnet/vendor/MODERNIZATION.md) of why, where, how and the original code, which Constitution 2.7.0 and [ADR 0019](../adr/0019-modernization-is-allowed-when-traceable.md) allow.

### Project files

Commit `19c1d1d` reverted the redundant project edits, so the earlier findings F-1 to F-3 are resolved: no project outside the vendored folder repeats the target framework, and `McpBridge.Application` references the `Abstractions` package again.

| Id | Finding |
|---|---|
| F-4 | `LangVersion` is `latest` in `Directory.Build.props`. The compiler used then depends on the installed SDK, and the C# language versioning guidance advises against it. Set it to `14.0`, so that both targets use C# 14 ([ADR 0026](../adr/0026-target-net-11-and-keep-net-10-lts-and-csharp-14.md)); removing it would give `net11.0` C# 15. |
| F-5 | `session-state/` and `.github/upgrades/` are tracked upgrade-tool output that still describes `net11.0` targets the projects no longer have. Remove both before the repository goes public. |

## 3. Behaviour defects

These are not style issues. Fix them before moving files, each with tests on both sides of the boundary (Constitution VII). B-1 and B-2 were checked with throwaway programs; B-3 to B-5 come from reading the code. The socket change that was listed as B-6 is now IP6-03 (section 10).

| Id | Where | Problem | Proposed fix |
|---|---|---|---|
| B-1 | `McpMessageClassifier.Classify` | A JSON array throws `InvalidOperationException`, and invalid JSON throws `JsonReaderException`. `"id": null` with a method is classified as a `Request` with an empty id. Text after the first JSON value is accepted. | Return `Result<McpClassification>`. Reject non-object roots and trailing data. Settle `"id": null` and batches against spec 005. |
| B-2 | `ApprovePrefixHandler` | It is not registered. Its `TimeSpan` argument cannot come from the container, and `IAuditLog` has no implementation. Nothing calls it through a host yet. | Pass the lifetime through typed options. Register the handler when an `IAuditLog` exists. Add a test that builds each host's container with `ValidateOnBuild`. |
| B-3 | `ApprovePrefixHandler`, `InMemoryIpApprovalRepository` | The approval is saved before the audit entry is written, so an audit failure leaves a decision with no entry (Constitution IV). `SaveAsync` clears domain events that nothing dispatched, and the context map says audit facts travel as events. | Make the save and the audit write one unit, and dispatch events before clearing them. Spec this with 006 and 007. |
| B-4 | `SqliteMigrator` | It runs every script each time, ignores `schema_version` and uses no transaction. Script 0001 can safely run again, but a later `ALTER TABLE` would fail on the second start. Nothing calls or tests it. | Skip applied versions, apply each script in a transaction, and test a second run. |
| B-5 | Bridge and connector hosts | The `McpBridge` section of `appsettings.json` is never bound. Editing limits there has no effect, and the bridge hard-codes its frame size and stream count. | Bind validated options (`ValidateOnStart`) using `TransportLimits.Validate`, or remove the unused keys. Keep the connector's loopback binding fixed in code. |

## 4. Enforcement

Markers: `E-1` (build settings) and `E-2` (architecture tests).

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
| L-13 | Files with several types | See "One type per file" below. | Split them (decision D-2). |
| L-14 | Test files | See "Tests that do not mirror the source" below. | Move or rename them. |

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
| 0a | SEC-01, SEC-03 and SEC-04, then SEC-02 and SEC-05 once D-6 and D-9 are decided | Each has a failing test first; certificate and rekey rules match the specs |
| 0b | Section 10, IPv6 | Listeners and engine connections are tested over IPv4 and IPv6 |
| 0 | Section 2, F-4 and F-5 | The build passes with only the .NET 10 SDK (`McpBridgeLtsOnly=true`) and CI passes |
| 1 | Section 3 | Each defect has a failing test first, then a fix |
| 2 | Section 4, build settings and `.editorconfig`, plus the code fixes the new rules require. Turn on CA1819 with C-4 and each new architecture test in the phase that makes it pass. | The build passes with warnings as errors |
| 3 | Section 5, moves and splits only | Test results are unchanged, the new architecture tests pass and history follows the moved files |
| 4 | Sections 6 and 12 | Tests and shared test vectors pass, and no `TODO(` markers remain |

B-3 and SEC-08 need design work in specs 006 and 007. They should not hold up phases 2 to 4. SEC-06 and VSEC-05 must be done with the handshake wrapper (T001-006). Settle D-7 before any interop claim.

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

## 9. Decisions

Decided by the owner on 2026-11-30. The last column holds the answer. Resume with new keys is being explored ([review](../../specs/004-e2e-sessions/resume-security-review.md)) and is not adopted.

| Id | Decision | Recommendation |
|---|---|---|
| D-1 | Keep rejecting low-order X25519 keys, which Noise rev 34 section 12.1 allows but discourages (spec 001, FR-001-13)? | **Decided:** keep rejecting them |
| D-2 | Require one top-level type per file? | **Decided:** yes (FR-011-09) |
| D-3 | Replace `IClock` with `TimeProvider`? | **Decided:** yes (FR-011-10) |
| D-4 | Allow one composition file at each layer root (L-2)? | **Decided:** rename them; the constitution allows one at each layer root |
| D-5 | Put the command and query interfaces in `SharedKernel/Cqrs/` (L-1)? **[ASSUMPTION]** that this meets Constitution V's "earns a `SharedKernel` type" | **Decided:** move them to the shared kernel |
| D-6 | Should a pinned or short-lived certificate be held for expiring within 14 days (SEC-02)? | **Decided:** by default, warn when less than the smaller of 7 days and half the lifetime remains; a fixed period only if the operator sets it (not recommended); a pin match is not held ([ADR 0022](../adr/0022-expiry-warnings-follow-certificate-lifetime.md)). Code pending (T001-032) |
| D-7 | Replace the hand-written HKDF with the .NET one, or amend the protocol to allow the vendored code (VSEC-01, VSEC-02)? | **Decided:** use the .NET HKDF, and keep BLAKE2 for compliance. Not yet built |
| D-8 | May the local UI also listen on IPv6 loopback (IP6-02)? | **Decided:** yes, loopback only ([ADR 0020](../adr/0020-local-ui-on-ipv4-and-ipv6-loopback.md)). Protocol and spec 006 amended; code pending |
| D-9 | Rekey with Noise `Rekey()`, as FR-004-07 says, or by renegotiation, as ADR 0015 says? | **Decided:** follow the protocol ([ADR 0021](../adr/0021-rekey-with-noise-rekey.md)). See the [rekey review](../../specs/004-e2e-sessions/rekey-precedence-review.md): three protocol conflicts remain |
| D-10 | **Settled 2026-11-30:** modernizing, copied code included, is allowed when each change records why, where, how and the original (Constitution 2.7.0, ADR 0019). | Done for the Noise library (spec 011, phase 1) |

## 10. IPv6

IPv6 support is an expected outcome. This was checked with throwaway programs on Windows, using the same web server as the hosts and the current engine code.

### What already works

| Area | Result |
|---|---|
| Engine address rules | `::1`, `fc00::/7` and IPv4-mapped private addresses are allowed. `fe80::/10`, zone-scoped and public IPv6 need the connection's opt-in. The IPv6 cloud metadata address stays refused. This matches ADR 0017. |
| Engine connection | The guarded handler connected to an `http://[::1]` engine URL with the real resolver. |
| IP approval prefixes | `/64` is the IPv6 default, covered by existing tests. |

### What the listeners accept

| Listen address | IPv4 loopback | IPv6 loopback |
|---|---|---|
| `0.0.0.0` | Yes | **No** |
| `127.0.0.1` | Yes | **No** |
| `[::1]` | No | Yes |
| `localhost` | Yes | Yes |
| `[::]` | Yes | Yes |

### Pending

| Id | Where | Problem | Proposed change |
|---|---|---|---|
| IP6-01 | Bridge `appsettings.json` | `https://0.0.0.0:7443` serves IPv4 only, although the protocol covers clients on IPv4 or IPv6 addresses. This is the main gap. | `https://[::]:7443`, which served both in the probe. Check on each hosting target, and confirm IP approval sees IPv4 clients as IPv4 (FR-002-02 normalizes mapped addresses). |
| IP6-02 | Connector local UI | `http://127.0.0.1:8765` is IPv4 only. | `http://localhost:8765` serves both loopbacks and stays local. The protocol also said `127.0.0.1` only, so it was amended with FR-006-10 (ADR 0020). The code is pending. The Node connector uses the same address. |
| IP6-03 | `GuardedEngineHttpHandler` (`22e3049`) | The socket is created as explicit `InterNetworkV6` with `DualMode`. IPv6 works, but the IPv4 fallback is gone: with `DOTNET_SYSTEM_NET_DISABLEIPV6=1` this code still uses IPv6. On an operating system without IPv6, every engine connection is expected to fail (inferred, not tested). | **Keep IPv6.** `new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true }` creates the same dual-mode IPv6 socket where supported and falls back to IPv4. An earlier version of this guide said to go back to that line without saying that it supports IPv6. |
| IP6-04 | Tests | No test connects through the handler over IPv6, or checks what the listeners accept. | Add both, and the Node equivalents. |

## 11. Encryption review

A review of the code and of its stated rules, with probes where noted. **It is not an external audit**, which the protocol requires before 1.0. Much of the encryption design is not built yet: no first-party code runs the handshake, signs or verifies identities, seals frames, checks revocation or chains audit entries, so none of that could be reviewed.

Severity is this review's judgement.

### What holds up

- Authenticated encryption and X25519 come from `libsodium` 1.0.22. A failed decryption does not advance the nonce, and the nonce limit is enforced.
- Message length limits are checked at the handshake and transport boundaries, with tests on both sides.
- All native return codes are checked, and low-order peer keys are rejected.
- `CertificatePin` compares in constant time. No code overrides TLS certificate validation.
- The .NET handshake passes the upstream cross-implementation vectors.

### First-party findings (marked in code)

| Id | Severity | Finding | Evidence and proposed change |
|---|---|---|---|
| SEC-01 | **High** | `TrustPolicy.Evaluate` never reads `NotBefore`. | A certificate not valid for another 30 days rated `PrivateCa` and was accepted. Reject beyond the 5-minute skew that spec 001 assumes, and test both sides. |
| SEC-02 | Medium | A certificate with 14 days or less left rates `Warn`, **even when pinned**. FR-001-12 recommends certificates of 7 days or less. | A fresh 7-day certificate was held, pinned or not. The protocol's table lists both "PINNED: accept" and "expires within 14 days: WARN", without saying which wins. Settled by [ADR 0022](../adr/0022-expiry-warnings-follow-certificate-lifetime.md); the code is pending (T001-032). |
| SEC-03 | Medium | A match on the next pin skips the weak key and expiry warnings. | Rotation to an RSA 1024 key rated `Pinned` and was accepted. **Decided** ([ADR 0023](../adr/0023-weak-keys-are-held-and-shown-as-a-risk.md)): a weak key is WARN on either pin and shown as a risk. Code pending (T001-033, T001-034). |
| SEC-04 | Low | `ApiKey.IsUsableAt` accepts the scope `None`. | The probe returned `True`. Reject `None` and undefined bits. |
| SEC-05 | Medium | Rekey counters add sent and received traffic. FR-004-07 and the data model set limits per direction. | With a limit of 10, 5 sent plus 5 received asked for a rekey. Count each direction. Also settle the conflict below (D-9). |
| SEC-06 | Design | `INoiseHandshake` has no disposal, transport keys or error state. | The vendored library accepts any Noise pattern and suite, and a handshake can still be called after an error. The wrapper must pin `Noise_XX_25519_ChaChaPoly_SHA256`, wipe keys and discard failed handshakes. |
| SEC-07 | Low | The bridge did not set the TLS version. | **Resolved** (spec 003, FR-003-14): the bridge listener accepts only TLS 1.3, tested on an endpoint set in configuration. This covers the bridge's own listener. A proxy that ends TLS in front of it is configured and checked separately. TLS is not the identity layer. |
| SEC-08 | Design | `IAuditLog` carries no signature or chain value. | Constitution IV requires signed audit entries. Resolve with B-3. |
| SEC-09 | Medium | `TrustPolicy.IsWeak` treats every key type except Ed25519, ECDSA P-256 and RSA as weak, so a stronger curve such as P-384 would be reported as weak, although FR-001-05 holds only weaker keys. | From reading the code; no code fills these facts yet. No marker added. **Decided** ([ADR 0025](../adr/0025-p384-and-p521-meet-the-minimum-key-policy.md)): P-384 and P-521 are allowed. Name the curve in the certificate facts (T001-038). |
| SEC-10 | Medium | The limits on connections waiting for approval are negotiated transport limits: `TransportLimits.Negotiate` takes the smaller of both sides for `MaxPendingPerPrefix` and `MaxPendingTotal`, so a peer could lower them. | From reading the protocol and the code; nothing enforces the limits yet. No marker added. Settle in spec 002. Limits on held certificate checks avoid this (ADR 0024). |

### Vendored C# findings (not marked in files, to keep the vendored diff small)

| Id | Severity | Finding | Evidence and proposed change |
|---|---|---|---|
| VSEC-01 | Medium (conformance) | `Noise/Hkdf.cs` implements HMAC and HKDF by hand (line 79 onwards). The protocol says HKDF MUST come from maintained libraries and never be hand-written. | `System.Security.Cryptography.HKDF` produced identical output in 4,000 random cases (two and three blocks). Replacing it changes vendored code, so Constitution XIII applies; the alternative is a protocol amendment (D-7). |
| VSEC-02 | Low | `Noise/Blake2s.cs` is a hash implemented in managed code, about 1,300 lines. | Not in the project's cipher suite, but shipped and selectable by protocol name. Settle with D-7. |
| VSEC-03 | Low (latent) | `Noise/Blake2b.cs` (lines 27 to 30) allocates for a 361-byte state. `libsodium` 1.0.22 reports 384 bytes. | **No overwrite today:** a marker-pattern test showed 361 bytes written. In about one allocation in four, only 376 bytes remain after alignment, so a library that used the full size would write past the end. Size it with `crypto_generichash_blake2b_statebytes()`. Not in the project's suite. |
| VSEC-04 | Low | Intermediate secrets on the stack are not wiped: `Hkdf.cs` (`tempKey`, `ipad`), `SymmetricState.cs` (lines 62, 92, 142), `HandshakeState.cs` (line 480), `CipherState.cs` (line 112). | Wipe with `CryptographicOperations.ZeroMemory`, which `Utilities.ZeroMemory` now calls. |
| VSEC-05 | Low | `HandshakeState` removes the message pattern before processing it (lines 274 and 364) and keeps no failed state. | Covered by SEC-06 if the wrapper enforces it. |
| VSEC-06 | Test gap | The `Rekey()` test cannot tell the fixed key bytes from the upstream bug, as its own comment says. | Add a known-answer test through the internal `CipherState`, comparing with an independent ChaCha20-Poly1305. |
| VSEC-07 | Low | `AssemblyInfo.cs` also grants internal access to `NoiseSocket.Tests`, which does not exist here. The assemblies are not signed. | Remove that grant. |
| VSEC-08 | Low | The `libsodium` imports set no library search path (CA5392, 17 results). | Restrict it with `DefaultDllImportSearchPaths`, after testing that native loading still works on each platform. |

### Node Noise code

It uses `@noble` libraries for the primitives, including HKDF. Compared with the C# code, from reading only:

- The handshake `writeMessage` and `readMessage` have no length checks; only the transport enforces the 65,535-byte limit.
- The public `HandshakeState` constructor accepts a fixed ephemeral private key, meant for test vectors. Reusing one in production would break the handshake's security. Move it behind a test-only entry point.
- Like the C# code, it keeps no failed state, and it does not wipe keys.
- The test that it rejects low-order keys is still open (T001-029).

### Documents that disagree with the code or each other

| Id | Document | Problem |
|---|---|---|
| DOC-1 | `docs/security/noise-dotnet.md` | It said the project never hand-writes cryptographic primitives, which VSEC-01 and VSEC-02 contradict. Corrected with this review, and the open findings added to the compliance register. |
| DOC-2 | ADR 0015 (corrected by ADR 0021) | It says rekeying is done by session renegotiation. FR-004-07 and the protocol require Noise `Rekey()` (D-9). Nothing calls either yet. |
| DOC-3 | Protocol trust table | Expiry settled by ADR 0022 (see SEC-02). A pinned certificate with a weak key is held (ADR 0023). An acceptance covers only the held connection (ADR 0023). |

## 12. Additional modernization points

The audit ran SDK 10.0.402 on a copy without `LangVersion`, so C# 14 applied, with every style and analyzer rule on. Points that need judgement, which no rule reports, were added by reading the code.

| Id | Change | Note |
|---|---|---|
| C-13 | Base the JSON reader options on `JsonSerializerOptions.Strict` (.NET 10). | Its unmapped member, duplicate property, nullable, constructor parameter and case settings match the current options. Keep the camel case policy. |
| C-14 | Use `System.Net.IPNetwork` for address ranges in `EngineAddressPolicy` and `IpPrefix`. | Security-relevant. `IPNetwork` also matched a mapped IPv4 address against an IPv4 range, so run the shared vectors, and check mapped, zone and host-bit cases. |
| C-15 | Use the `Convert.FromHexString` overload that returns `OperationStatus`. | Replaces exception handling in `CertificatePin`. |
| C-16 | Replace the backing field in `Result<T>` (IDE0032). | Auto-property or the C# 14 `field` keyword. |
| C-17 | Convert `JsonElement` to `JsonNode` without parsing raw text again. | Engine plugin code. |
| C-18 | Use `ILogger` with `[LoggerMessage]` in the two console hosts. | Keep to metadata only (Constitution VIII). |
| C-19 | Use `System.CommandLine` and asynchronous writes in the CLI. | Add the package under Constitution XIII. |
| C-20 | Use the options pattern with validation at start. | Includes the approval lifetime and the environment variables. |
| C-21 | Use `TypedResults` with response records. | Hosts. |
| C-22 | Use the asynchronous ADO.NET methods in the migrator. | With B-4. |
| C-23 | Fix the XML comment errors (CS1570, CS1573). | Needed before documentation generation is on (section 4). |
| C-24 | Plan the move from xunit 2.9.3 to xunit v3. | **[ASSUMPTION]** that it is wanted; plan it separately. |
| C-26 | Remove task ids, names and milestones from comments and messages. | The table in section 6. |
| C-27 | Split the long methods. | The table in section 6. |

`C-12` was resolved by `5eb12a7`, and `C-25` is not used.

**Not marked, on purpose:**

- Style preferences, not modernization: expression bodies (IDE0021 to IDE0023), unused expression values (IDE0058), turning `if` into a conditional (IDE0046), extra parentheses (IDE0048) and filling every `switch` case (IDE0072).
- `CA` rules that conflict with project rules (section 4).
- Vendored code is not marked inline: its modernization is recorded in `src/dotnet/vendor/MODERNIZATION.md`, with the points considered and not applied. `DllImport` stays on purpose: with `LibraryImport`, removing a `libsodium` return check no longer stopped the build.
- The Node stack: outside the .NET and C# goal. Its pending points are in sections 10 and 11.

### Vendored Noise: interfaces and types

Raised by the owner. An earlier version of this guide said that changing the names was blocked by the vendoring rule. **That was a wrong reading**: the copied library is already an exception under Constitution XIII, which asks for changes to be recorded. Constitution 2.7.0 now says so.

| Id | Breach | Status |
|---|---|---|
| VN-1 | All 5 interfaces lacked the `I` prefix | **Done** (NM-04). IDE1006 and CA1715 report nothing |
| VN-2 | Handshake results were unnamed three-part tuples | **Done** for the public methods (NM-07). The internal key split stays a tuple |
| VN-3 | Type parameters lacked the `T` prefix | **Done** (NM-05) |
| VN-4 | Interfaces shared files with their implementations | **Done** (NM-06). Private nested types stay |
| VN-5 | `ProtocolConfig` could change after construction | **Done** with `init` properties (NM-08) |

Still open in the vendored code, outside modernization: VSEC-01 to VSEC-08, nullable reference types, and primary constructors (see the record).

## 13. Marker index

142 markers. Find them with `git grep -n "TODO("`, or in the Task List of the IDE. A row listed above with no marker is a vendored, Node or document finding. Line numbers are as of this review.

| Id | Places |
|---|---|
| SEC-01 | [TrustPolicy.cs:12](../../src/dotnet/McpBridge.Domain/Trust/Certificates/TrustPolicy.cs#L12), [TrustPolicyTests.cs:5](../../tests/dotnet/McpBridge.Domain.Tests/Trust/Certificates/TrustPolicyTests.cs#L5) |
| SEC-02 | [TrustPolicy.cs:57](../../src/dotnet/McpBridge.Domain/Trust/Certificates/TrustPolicy.cs#L57) |
| SEC-03 | [TrustPolicy.cs:75](../../src/dotnet/McpBridge.Domain/Trust/Certificates/TrustPolicy.cs#L75), [TrustPolicyTests.cs:6](../../tests/dotnet/McpBridge.Domain.Tests/Trust/Certificates/TrustPolicyTests.cs#L6) |
| SEC-04 | [ApiKey.cs:76](../../src/dotnet/McpBridge.Domain/Trust/ApiKeys/ApiKey.cs#L76) |
| SEC-05 | [BridgedSession.cs:69](../../src/dotnet/McpBridge.Domain/Channel/Sessions/BridgedSession.cs#L69) |
| SEC-06 | [INoiseHandshake.cs:4](../../src/dotnet/McpBridge.Infrastructure/Crypto/Noise/INoiseHandshake.cs#L4) |
| SEC-08 | [IAuditLog.cs:3](../../src/dotnet/McpBridge.Application/Operations/Ports/IAuditLog.cs#L3) |
| IP6-01 | [Program.cs:9](../../src/dotnet/McpBridge.Bridge.Host/Program.cs#L9) |
| IP6-02 | [Program.cs:9](../../src/dotnet/McpBridge.Connector.Host/Program.cs#L9) |
| IP6-03 | [GuardedEngineHttpHandler.cs:32](../../src/dotnet/McpBridge.Infrastructure/Endpoints/EngineConnections/GuardedEngineHttpHandler.cs#L32) |
| IP6-04 | [EngineAddressTests.cs:72](../../tests/dotnet/McpBridge.Infrastructure.Tests/Endpoints/EngineConnections/EngineAddressTests.cs#L72) |
| B-1 | [McpMessageClassifier.cs:15](../../src/dotnet/McpBridge.Application/Messaging/Lem/MapMcpMessage/McpMessageClassifier.cs#L15) |
| B-2 | [DependencyInjection.cs:12](../../src/dotnet/McpBridge.Application/DependencyInjection.cs#L12) |
| B-3 | [ApprovePrefixHandler.cs:42](../../src/dotnet/McpBridge.Application/Trust/IpApprovals/ApprovePrefix/ApprovePrefixHandler.cs#L42), [InMemoryIpApprovalRepository.cs:31](../../src/dotnet/McpBridge.Infrastructure/Trust/IpApprovals/InMemoryIpApprovalRepository.cs#L31) |
| B-4 | [SqliteMigrator.cs:8](../../src/dotnet/McpBridge.Infrastructure/Persistence/Sqlite/SqliteMigrator.cs#L8) |
| B-5 | [Program.cs:19](../../src/dotnet/McpBridge.Bridge.Host/Program.cs#L19), [Program.cs:13](../../src/dotnet/McpBridge.Connector.Host/Program.cs#L13) |
| F-4 | [Directory.Build.props:5](../../Directory.Build.props#L5) |
| E-1 | [Directory.Build.props:10](../../Directory.Build.props#L10) |
| E-2 | [LayerRulesTests.cs:5](../../tests/dotnet/McpBridge.Architecture.Tests/LayerRulesTests.cs#L5) |
| L-1 | [ICommand.cs:3](../../src/dotnet/McpBridge.Application/Abstractions/ICommand.cs#L3), [IQueryHandler.cs:1](../../src/dotnet/McpBridge.Application/Abstractions/IQueryHandler.cs#L1), [Unit.cs:1](../../src/dotnet/McpBridge.Application/Abstractions/Unit.cs#L1) |
| L-2 | [DependencyInjection.cs:6](../../src/dotnet/McpBridge.Application/DependencyInjection.cs#L6), [DependencyInjection.cs:8](../../src/dotnet/McpBridge.Infrastructure/DependencyInjection.cs#L8) |
| L-3 | [EngineStreamFraming.cs:3](../../src/dotnet/McpBridge.Application/Endpoints/EnginePlugins/Ports/EngineStreamFraming.cs#L3), [IEnginePlugin.cs:6](../../src/dotnet/McpBridge.Application/Endpoints/EnginePlugins/Ports/IEnginePlugin.cs#L6) |
| L-4 | [EngineStreamFraming.cs:4](../../src/dotnet/McpBridge.Application/Endpoints/EnginePlugins/Ports/EngineStreamFraming.cs#L4) |
| L-5 | [ListPendingQuery.cs:4](../../src/dotnet/McpBridge.Application/Trust/IpApprovals/ListPending/ListPendingQuery.cs#L4) |
| L-6 | [IIdGenerator.cs:3](../../src/dotnet/McpBridge.Application/Trust/IpApprovals/ListPending/IIdGenerator.cs#L3) |
| L-7 | [INoiseHandshake.cs:3](../../src/dotnet/McpBridge.Infrastructure/Crypto/Noise/INoiseHandshake.cs#L3) |
| L-8 | [Base32.cs:1](../../src/dotnet/McpBridge.SharedKernel/Encoding/Base32.cs#L1) |
| L-9 | [EngineJsonReader.cs:9](../../src/dotnet/McpBridge.Infrastructure/Endpoints/EnginePlugins/EngineJsonReader.cs#L9) |
| L-10 | [Program.cs:3](../../src/dotnet/McpBridge.Client.Host/Program.cs#L3), [Program.cs:6](../../src/dotnet/McpBridge.LocalClient.LlmEngine/Program.cs#L6) |
| L-11 | [LocalUiEndpoints.cs:5](../../src/dotnet/McpBridge.Connector.Host/Features/LocalUi/LocalUiEndpoints.cs#L5) |
| L-12 | [ApprovePrefixCommand.cs:6](../../src/dotnet/McpBridge.Application/Trust/IpApprovals/ApprovePrefix/ApprovePrefixCommand.cs#L6), [IpApproval.cs:52](../../src/dotnet/McpBridge.Domain/Trust/IpApprovals/IpApproval.cs#L52) |
| L-13 | [ICommand.cs:4](../../src/dotnet/McpBridge.Application/Abstractions/ICommand.cs#L4), [IQueryHandler.cs:2](../../src/dotnet/McpBridge.Application/Abstractions/IQueryHandler.cs#L2), [EngineStreamFraming.cs:5](../../src/dotnet/McpBridge.Application/Endpoints/EnginePlugins/Ports/EngineStreamFraming.cs#L5), [IEnginePlugin.cs:7](../../src/dotnet/McpBridge.Application/Endpoints/EnginePlugins/Ports/IEnginePlugin.cs#L7), [McpMessageClassifier.cs:4](../../src/dotnet/McpBridge.Application/Messaging/Lem/MapMcpMessage/McpMessageClassifier.cs#L4), [ListPendingQuery.cs:5](../../src/dotnet/McpBridge.Application/Trust/IpApprovals/ListPending/ListPendingQuery.cs#L5), [BridgedSession.cs:6](../../src/dotnet/McpBridge.Domain/Channel/Sessions/BridgedSession.cs#L6), [DispatchPolicy.cs:1](../../src/dotnet/McpBridge.Domain/Endpoints/Availability/DispatchPolicy.cs#L1), [EngineConnection.cs:1](../../src/dotnet/McpBridge.Domain/Endpoints/EngineConnections/EngineConnection.cs#L1), [EnginePluginSpec.cs:5](../../src/dotnet/McpBridge.Domain/Endpoints/EnginePlugins/EnginePluginSpec.cs#L5), [Endpoint.cs:3](../../src/dotnet/McpBridge.Domain/Endpoints/Registry/Endpoint.cs#L3), [ChunkPlan.cs:1](../../src/dotnet/McpBridge.Domain/Messaging/Chunking/ChunkPlan.cs#L1), [LemKind.cs:1](../../src/dotnet/McpBridge.Domain/Messaging/Lem/LemKind.cs#L1), [AdminOperator.cs:3](../../src/dotnet/McpBridge.Domain/Operations/Operators/AdminOperator.cs#L3), [ApiKey.cs:5](../../src/dotnet/McpBridge.Domain/Trust/ApiKeys/ApiKey.cs#L5), [CertificateFacts.cs:1](../../src/dotnet/McpBridge.Domain/Trust/Certificates/CertificateFacts.cs#L1), [TrustLevel.cs:1](../../src/dotnet/McpBridge.Domain/Trust/Certificates/TrustLevel.cs#L1), [IpApproval.cs:5](../../src/dotnet/McpBridge.Domain/Trust/IpApprovals/IpApproval.cs#L5), [IpApprovalEvents.cs:4](../../src/dotnet/McpBridge.Domain/Trust/IpApprovals/IpApprovalEvents.cs#L4), [IpPrefix.cs:5](../../src/dotnet/McpBridge.Domain/Trust/IpApprovals/IpPrefix.cs#L5), [PendingGate.cs:1](../../src/dotnet/McpBridge.Domain/Trust/IpApprovals/PendingGate.cs#L1), [ErrorActions.cs:1](../../src/dotnet/McpBridge.SharedKernel/Errors/ErrorActions.cs#L1), [NodeId.cs:1](../../src/dotnet/McpBridge.SharedKernel/Identity/NodeId.cs#L1), [IClock.cs:2](../../src/dotnet/McpBridge.SharedKernel/Time/IClock.cs#L2) |
| L-14 | [McpMessageClassifierTests.cs:7](../../tests/dotnet/McpBridge.Application.Tests/Messaging/Lem/McpMessageClassifierTests.cs#L7), [ApprovePrefixHandlerTests.cs:11](../../tests/dotnet/McpBridge.Application.Tests/Trust/IpApprovals/ApprovePrefixHandlerTests.cs#L11), [ChunkingTests.cs:6](../../tests/dotnet/McpBridge.Domain.Tests/Messaging/Chunking/ChunkingTests.cs#L6), [OperatorTests.cs:5](../../tests/dotnet/McpBridge.Domain.Tests/Operations/Operators/OperatorTests.cs#L5), [IpApprovalTests.cs:53](../../tests/dotnet/McpBridge.Domain.Tests/Trust/IpApprovals/IpApprovalTests.cs#L53), [EnginePluginSpecTests.cs:7](../../tests/dotnet/McpBridge.Infrastructure.Tests/Endpoints/EnginePlugins/EnginePluginSpecTests.cs#L7) |
| C-1 | [Crc32C.cs:3](../../src/dotnet/McpBridge.Infrastructure/Integrity/Crc32C.cs#L3) |
| C-2 | [ApprovePrefixHandler.cs:10](../../src/dotnet/McpBridge.Application/Trust/IpApprovals/ApprovePrefix/ApprovePrefixHandler.cs#L10), [DependencyInjection.cs:13](../../src/dotnet/McpBridge.Infrastructure/DependencyInjection.cs#L13), [IClock.cs:1](../../src/dotnet/McpBridge.SharedKernel/Time/IClock.cs#L1) |
| C-3 | [CliRouter.cs:4](../../src/dotnet/McpBridge.Cli/Features/CliRouter.cs#L4), [EngineConnection.cs:9](../../src/dotnet/McpBridge.Domain/Endpoints/EngineConnections/EngineConnection.cs#L9), [EnginePluginSpec.cs:41](../../src/dotnet/McpBridge.Domain/Endpoints/EnginePlugins/EnginePluginSpec.cs#L41), [EnginePluginFactory.cs:14](../../src/dotnet/McpBridge.Infrastructure/Endpoints/EnginePlugins/EnginePluginFactory.cs#L14), [JsonHttpEnginePlugin.cs:16](../../src/dotnet/McpBridge.Infrastructure/Endpoints/EnginePlugins/JsonHttpEnginePlugin.cs#L16), [ErrorActions.cs:11](../../src/dotnet/McpBridge.SharedKernel/Errors/ErrorActions.cs#L11) |
| C-4 | [AuditEntry.cs:3](../../src/dotnet/McpBridge.Domain/Operations/Audit/AuditEntry.cs#L3), [AdminOperator.cs:32](../../src/dotnet/McpBridge.Domain/Operations/Operators/AdminOperator.cs#L32), [ApiKey.cs:37](../../src/dotnet/McpBridge.Domain/Trust/ApiKeys/ApiKey.cs#L37) |
| C-5 | [TrustPolicy.cs:3](../../src/dotnet/McpBridge.Domain/Trust/Certificates/TrustPolicy.cs#L3) |
| C-6 | [EnginePluginSpec.cs:174](../../src/dotnet/McpBridge.Domain/Endpoints/EnginePlugins/EnginePluginSpec.cs#L174), [JsonHttpEnginePlugin.cs:88](../../src/dotnet/McpBridge.Infrastructure/Endpoints/EnginePlugins/JsonHttpEnginePlugin.cs#L88) |
| C-7 | [DispatchPolicy.cs:24](../../src/dotnet/McpBridge.Domain/Endpoints/Availability/DispatchPolicy.cs#L24), [PendingGate.cs:6](../../src/dotnet/McpBridge.Domain/Trust/IpApprovals/PendingGate.cs#L6) |
| C-8 | [IpPrefix.cs:48](../../src/dotnet/McpBridge.Domain/Trust/IpApprovals/IpPrefix.cs#L48) |
| C-9 | [LemKind.cs:7](../../src/dotnet/McpBridge.Domain/Messaging/Lem/LemKind.cs#L7), [LogEventName.cs:3](../../src/dotnet/McpBridge.Domain/Operations/Logging/LogEventName.cs#L3), [TrustLevel.cs:31](../../src/dotnet/McpBridge.Domain/Trust/Certificates/TrustLevel.cs#L31), [ErrorActions.cs:12](../../src/dotnet/McpBridge.SharedKernel/Errors/ErrorActions.cs#L12), [NodeId.cs:10](../../src/dotnet/McpBridge.SharedKernel/Identity/NodeId.cs#L10) |
| C-10 | [McpMessageClassifier.cs:21](../../src/dotnet/McpBridge.Application/Messaging/Lem/MapMcpMessage/McpMessageClassifier.cs#L21), [ListPendingQuery.cs:17](../../src/dotnet/McpBridge.Application/Trust/IpApprovals/ListPending/ListPendingQuery.cs#L17), [BridgedSession.cs:24](../../src/dotnet/McpBridge.Domain/Channel/Sessions/BridgedSession.cs#L24), [Endpoint.cs:24](../../src/dotnet/McpBridge.Domain/Endpoints/Registry/Endpoint.cs#L24), [Endpoint.cs:31](../../src/dotnet/McpBridge.Domain/Endpoints/Registry/Endpoint.cs#L31), [TrustPolicy.cs:71](../../src/dotnet/McpBridge.Domain/Trust/Certificates/TrustPolicy.cs#L71), [JsonHttpEnginePlugin.cs:139](../../src/dotnet/McpBridge.Infrastructure/Endpoints/EnginePlugins/JsonHttpEnginePlugin.cs#L139), [InMemoryIpApprovalRepository.cs:22](../../src/dotnet/McpBridge.Infrastructure/Trust/IpApprovals/InMemoryIpApprovalRepository.cs#L22), [AggregateRoot.cs:8](../../src/dotnet/McpBridge.SharedKernel/Primitives/AggregateRoot.cs#L8), [Entity.cs:6](../../src/dotnet/McpBridge.SharedKernel/Primitives/Entity.cs#L6), [LayerRulesTests.cs:6](../../tests/dotnet/McpBridge.Architecture.Tests/LayerRulesTests.cs#L6) |
| C-11 | [ApprovePrefixHandlerTests.cs:12](../../tests/dotnet/McpBridge.Application.Tests/Trust/IpApprovals/ApprovePrefixHandlerTests.cs#L12) |
| C-13 | [EngineJsonReader.cs:13](../../src/dotnet/McpBridge.Infrastructure/Endpoints/EnginePlugins/EngineJsonReader.cs#L13) |
| C-14 | [EngineAddressPolicy.cs:14](../../src/dotnet/McpBridge.Domain/Endpoints/EngineConnections/EngineAddressPolicy.cs#L14), [IpPrefix.cs:126](../../src/dotnet/McpBridge.Domain/Trust/IpApprovals/IpPrefix.cs#L126) |
| C-15 | [CertificatePin.cs:15](../../src/dotnet/McpBridge.Domain/Trust/Certificates/CertificatePin.cs#L15) |
| C-16 | [Result.cs:25](../../src/dotnet/McpBridge.SharedKernel/Results/Result.cs#L25) |
| C-17 | [JsonHttpEnginePlugin.cs:97](../../src/dotnet/McpBridge.Infrastructure/Endpoints/EnginePlugins/JsonHttpEnginePlugin.cs#L97) |
| C-18 | [Program.cs:4](../../src/dotnet/McpBridge.Client.Host/Program.cs#L4), [Program.cs:7](../../src/dotnet/McpBridge.LocalClient.LlmEngine/Program.cs#L7) |
| C-19 | [CliRouter.cs:3](../../src/dotnet/McpBridge.Cli/Features/CliRouter.cs#L3) |
| C-20 | [ApprovePrefixHandler.cs:11](../../src/dotnet/McpBridge.Application/Trust/IpApprovals/ApprovePrefix/ApprovePrefixHandler.cs#L11), [Program.cs:20](../../src/dotnet/McpBridge.Bridge.Host/Program.cs#L20), [Program.cs:8](../../src/dotnet/McpBridge.LocalClient.LlmEngine/Program.cs#L8) |
| C-21 | [Program.cs:31](../../src/dotnet/McpBridge.Bridge.Host/Program.cs#L31), [LocalUiEndpoints.cs:6](../../src/dotnet/McpBridge.Connector.Host/Features/LocalUi/LocalUiEndpoints.cs#L6) |
| C-22 | [SqliteMigrator.cs:9](../../src/dotnet/McpBridge.Infrastructure/Persistence/Sqlite/SqliteMigrator.cs#L9) |
| C-23 | [ApprovePrefixCommand.cs:5](../../src/dotnet/McpBridge.Application/Trust/IpApprovals/ApprovePrefix/ApprovePrefixCommand.cs#L5), [EngineJsonReader.cs:91](../../src/dotnet/McpBridge.Infrastructure/Endpoints/EnginePlugins/EngineJsonReader.cs#L91), [VectorsPresentTests.cs:3](../../tests/dotnet/McpBridge.Interop.Tests/VectorsPresentTests.cs#L3) |
| C-24 | [Directory.Packages.props:34](../../Directory.Packages.props#L34) |
| C-26 | [IEnginePlugin.cs:24](../../src/dotnet/McpBridge.Application/Endpoints/EnginePlugins/Ports/IEnginePlugin.cs#L24), [BridgeChannelGrpcService.cs:6](../../src/dotnet/McpBridge.Bridge.Host/Features/Channel/BridgeChannelGrpcService.cs#L6), [Program.cs:5](../../src/dotnet/McpBridge.Client.Host/Program.cs#L5), [LocalUiEndpoints.cs:7](../../src/dotnet/McpBridge.Connector.Host/Features/LocalUi/LocalUiEndpoints.cs#L7), [Program.cs:10](../../src/dotnet/McpBridge.Connector.Host/Program.cs#L10), [DispatchPolicy.cs:10](../../src/dotnet/McpBridge.Domain/Endpoints/Availability/DispatchPolicy.cs#L10), [INoiseHandshake.cs:5](../../src/dotnet/McpBridge.Infrastructure/Crypto/Noise/INoiseHandshake.cs#L5), [DependencyInjection.cs:14](../../src/dotnet/McpBridge.Infrastructure/DependencyInjection.cs#L14), [InMemoryIpApprovalRepository.cs:9](../../src/dotnet/McpBridge.Infrastructure/Trust/IpApprovals/InMemoryIpApprovalRepository.cs#L9), [Program.cs:9](../../src/dotnet/McpBridge.LocalClient.LlmEngine/Program.cs#L9) |
| C-27 | [EnginePluginSpec.cs:66](../../src/dotnet/McpBridge.Domain/Endpoints/EnginePlugins/EnginePluginSpec.cs#L66), [EnginePluginSpec.cs:151](../../src/dotnet/McpBridge.Domain/Endpoints/EnginePlugins/EnginePluginSpec.cs#L151), [TrustPolicy.cs:13](../../src/dotnet/McpBridge.Domain/Trust/Certificates/TrustPolicy.cs#L13), [EngineJsonReader.cs:43](../../src/dotnet/McpBridge.Infrastructure/Endpoints/EnginePlugins/EngineJsonReader.cs#L43), [JsonHttpEnginePlugin.cs:25](../../src/dotnet/McpBridge.Infrastructure/Endpoints/EnginePlugins/JsonHttpEnginePlugin.cs#L25), [JsonHttpEnginePlugin.cs:116](../../src/dotnet/McpBridge.Infrastructure/Endpoints/EnginePlugins/JsonHttpEnginePlugin.cs#L116) |
