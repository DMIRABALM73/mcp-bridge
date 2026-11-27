# Tasks: Deployment: shared-host site with in-process bridge (mode B)

Spec: [spec.md](spec.md) · Plan: [plan.md](plan.md)

Format: `- [ ] T<feature>-<seq> [P] [US<n>] (M<n>) <what> in <path>`. `[P]` = can run in parallel with the previous task.

## Phase 1: Setup

- [ ] T009-001 (M3) Spike harness: `ws` server on `/mcpbridge`, heartbeat logger, event-loop monitor in `src/node/tools/shared-host-spike/`
- [ ] T009-002 [P] (M3) Spike client for the home machine with reconnect timing in `src/node/tools/shared-host-spike/client.ts`

## Phase 2: US1 Spike

- [ ] T009-003 [US1] (M3) Run 24 h spike and record results in this folder in `specs/009-deployment-shared-host/spike-results.md`

## Phase 3: US2 Worker thread bridge

- [ ] T009-004 [US2] (M3) Bridge worker entry that loads keys and DB in `src/node/packages/bridge/src/host/worker.ts`
- [ ] T009-005 [US2] (M3) Worker link used by `BridgeClientTransport` in `src/node/packages/emcpc/src/infrastructure/worker-link.ts`
- [ ] T009-006 [US2] (M3) Load test: 16 sessions, event-loop delay p99 < 50 ms in `src/node/packages/bridge/test/load/`

## Phase 4: US3 Mode A fallback

- [ ] T009-007 [P] [US3] (M3) Example configs for mode A (VPS relay) and mode B (in-process) in `examples/shared-host/`

## Done when

- Every FR-009-NN has a passing test that names it.
- Both stacks pass the vectors this feature owns.
- `/speckit.analyze` reports no CRITICAL or HIGH findings.
