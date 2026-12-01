# Tasks: Logging and storage

Spec: [spec.md](spec.md) · Plan: [plan.md](plan.md)

Format: `- [ ] T<feature>-<seq> [P] [US<n>] (M<n>) <what> in <path>`. `[P]` = can run in parallel with the previous task.

## Phase 1: Foundational

- [ ] T007-001 (M1) Write migration 0001 with all tables and indexes in `src/dotnet/McpBridge.Infrastructure/Persistence/Sqlite/Migrations/0001_initial.sql`
- [ ] T007-002 (M1) Implement migration runner with schema version table in `src/dotnet/McpBridge.Infrastructure/Persistence/Sqlite/SqliteMigrator.cs`
- [ ] T007-003 [P] (M1) Implement `LogEventName` catalogue for every event in the protocol table in `src/dotnet/McpBridge.Domain/Operations/Logging/LogEventName.cs`

## Phase 2: US1 Daily files

- [ ] T007-004 [US1] (M1) Serilog configuration with 5 MB roll and file naming in `src/dotnet/McpBridge.Infrastructure/Logging/LoggingSetup.cs`

## Phase 3: US2 Chain

- [ ] T007-005 [P] [US2] (M1) Test HMAC chain and verifier in `tests/dotnet/McpBridge.Infrastructure.Tests/Logging/HmacChainTests.cs`
- [ ] T007-006 [US2] (M1) Implement `HmacChain` and daily checkpoint in `src/dotnet/McpBridge.Infrastructure/Logging/HmacChain.cs`

## Phase 4: US3 Long-term storage

- [ ] T007-007 [US3] (M1) Import closed files into `events`; prune and pseudonymise in `src/dotnet/McpBridge.Infrastructure/Logging/LogImporter.cs`

## Phase 5: US4 Secrets

- [ ] T007-008 [US4] (M1) Secret store: DPAPI (Windows), keychain/libsecret, 0600 key file in `src/dotnet/McpBridge.Infrastructure/Secrets/`
- [ ] T007-009 [US4] (M1) Test: no key material in SQLite or logs in `tests/dotnet/McpBridge.Infrastructure.Tests/Secrets/NoSecretsAtRestTests.cs`

## Phase 6: Interop and hardening

- [ ] T007-010 [P] (M2) Node: pino + pino-roll, `better-sqlite3` -> `node:sqlite` -> `sql.js` fallback in `packages/core/src/infrastructure/persistence/`
- [ ] T007-011 (M3) Encrypted SQLite on shared hosts (SQLCipher-compatible) or metadata-only mode in `packages/bridge/src/infrastructure/persistence/`

## Result content (ADR 0029)

- [ ] T007-012 (M1) Keep result content out of log files and the database (FR-007-04; spec 005, FR-005-49): test with redacted payload logging on that no result byte is stored, and that its metadata still is, first in `tests/dotnet/McpBridge.Infrastructure.Tests/Logging/ResultContentTests.cs`, then enforce it in `src/dotnet/McpBridge.Infrastructure/Logging/`
- [ ] T007-013 (M1) Tell users that no bridge component saves results (spec 005, FR-005-49): saving, the location, its accessibility and permissions are theirs, and advise their application to take the location only from its own settings, keep users apart and, on a failed save, warn at once and log without content, in `README.md`
- [ ] T007-014 (M1) Expire optional payload logs (FR-007-11): test that nothing is recorded while it is off, that content one day under the limit stays and content over it is erased from files, database and backups, that the chain still verifies afterwards, and the limits of the setting, first in `tests/dotnet/McpBridge.Infrastructure.Tests/Logging/PayloadRetentionTests.cs`, then implement in `src/dotnet/McpBridge.Infrastructure/Logging/`

## Done when

- Every FR-007-NN has a passing test that names it.
- Both stacks pass the vectors this feature owns.
- `/speckit.analyze` reports no CRITICAL or HIGH findings.
