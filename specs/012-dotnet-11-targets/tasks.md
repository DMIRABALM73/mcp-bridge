# Tasks: .NET 11 and .NET 10 LTS targets with C# 14

Spec: [spec.md](spec.md) · Plan: [plan.md](plan.md)

Format: `- [ ] T<NNN>-<seq> [P] [US<n>] (M<n>) <verb> <what> in <path>`. `[P]` = can run in parallel.

## Phase 1: Setup

- [ ] T012-001 (M1) Record the baseline before any build change (build warnings, passed and skipped tests per project, vectors, and the two long hash tests enabled for the run only) in `specs/012-dotnet-11-targets/verification.md`

## Phase 2: Foundational

- [ ] T012-002 [US1] (M1) Set both targets, the .NET 10 only switch and `LangVersion` `14.0`, and remove `TODO(F-4)`, in `Directory.Build.props`

## Phase 3: US1 (P1)

- [ ] T012-003 [US1] (M1) Build and test both targets, fix or justify each new warning, and record the results in `specs/012-dotnet-11-targets/verification.md`
- [ ] T012-004 [US1] (M1) Prove that a C# 15 construct fails on both targets, using a scratch copy, and record it in `specs/012-dotnet-11-targets/verification.md`

## Phase 4: US2 (P1)

- [ ] T012-005 [US2] (M1) With only SDK 10 in use, on a scratch copy, prove that the switch builds and tests `net10.0` and that the build without it fails with NETSDK1045, and record both in `specs/012-dotnet-11-targets/verification.md`

## Phase 5: US3 (P2)

- [ ] T012-006 [US3] (M1) Publish each app for `net10.0`, check the runtime it needs, and document the publish, run, build, test and switch commands in `README.md`

## Phase 6: Interop and hardening

- [ ] T012-007 (M1) Run the shared vectors, the copied library's vectors and the two long hash tests on both targets and compare them with the baseline in `specs/012-dotnet-11-targets/verification.md`
- [ ] T012-008 [US1] (M1) Add the job for both targets on Linux and Windows and the SDK 10 only job that checks its SDK version in `.github/workflows/ci.yml`
- [ ] T012-009 [P] (M1) Record both targets for the cryptographic code in `docs/security/crypto-compliance-register.md` and `docs/security/noise-dotnet.md`

## Phase 7: Polish

- [ ] T012-010 [P] [US1] (M1) Open and build the solutions in Visual Studio 2026 and VS Code, check the launch profiles, and record the results in `specs/012-dotnet-11-targets/verification.md`
- [ ] T012-011 (M1) Remove the "still targets `net10.0` only" sentence in `src/dotnet/CLAUDE.md` and `.github/instructions/dotnet.instructions.md`, and run the mirror check
- [ ] T012-012 (M1) Remove the `TODO(F-4)` marker row, update the marker count and mark F-4 resolved in `docs/architecture/csharp-standards-change-guide.md`, and drop F-4 from T011-009 in `specs/011-csharp-standards/tasks.md`

## Coverage

| Requirement | Tasks |
|---|---|
| FR-012-01 | T012-002, T012-003, T012-010 |
| FR-012-02 | T012-002, T012-004, T012-012 |
| FR-012-03, FR-012-04 | T012-002, T012-005 |
| FR-012-05 | T012-006 |
| FR-012-06 | T012-001, T012-007 |
| FR-012-07 | T012-008 |
| FR-012-08 | T012-006, T012-011 |
| FR-012-09 | T012-009 |
