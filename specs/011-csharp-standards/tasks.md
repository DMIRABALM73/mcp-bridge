# Tasks: C# modernization to .NET 10 and C# 14 standards

Spec: [spec.md](spec.md) · Plan: [plan.md](plan.md)

Format: `- [ ] T<NNN>-<seq> [P] [US<n>] (M<n>) <verb> <what> in <path>`. `[P]` = can run in parallel.

## Phase 1: Copied Noise library

- [x] T011-001 (M1) Record the public API and run the two skipped hash tests before any change, in `src/dotnet/vendor/Noise.Tests/`
- [x] T011-002 [US1] (M1) Apply the listed mechanical C# modernizations in `src/dotnet/vendor/Noise/` and `Noise.Tests/`
- [x] T011-003 [US2] (M1) Rename interfaces and type parameters, give each interface its own file, and name the handshake results in `src/dotnet/vendor/Noise/`
- [x] T011-004 [US1] (M1) Adopt framework APIs only where behaviour and guards are unchanged in `src/dotnet/vendor/Noise/`
- [x] T011-005 [US1] (M1) Write the change record in `src/dotnet/vendor/MODERNIZATION.md` and point each changed file to it
- [x] T011-006 (M1) Verify vectors, skipped tests, public API, native-call guard and an SDK 10 only build
- [x] T011-007 [P] (M1) Update `src/dotnet/vendor/README.md`, `docs/security/noise-dotnet.md` and the change guide

## Phase 2: First-party code

- [ ] T011-008 (M1) Resolve the layout markers (`TODO(L-*)`) in `src/dotnet/McpBridge.*` and `tests/dotnet/`, with a change record in this folder
- [ ] T011-009 (M1) Resolve the modernization markers (`TODO(C-*)`, `TODO(E-*)`, `TODO(F-4)`) in `src/dotnet/McpBridge.*`, `tests/dotnet/` and the build files

## Phase 3: IPv6

- [ ] T011-010 [US3] (M1) Resolve `TODO(IP6-*)` in the hosts, the engine handler and their tests; amend spec 006 first for the connector listener

## Coverage

| Requirement | Tasks |
|---|---|
| FR-011-01 | T011-002..004, T011-008, T011-009 |
| FR-011-02 | T011-005, T011-008, T011-009 |
| FR-011-03, 04, 07 | T011-001, T011-006 |
| FR-011-05, 06 | T011-003 |
| FR-011-08 | T011-010 |
