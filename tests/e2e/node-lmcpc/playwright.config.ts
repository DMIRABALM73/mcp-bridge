import { defineConfig, devices } from "@playwright/test";

// Loopback only by design (FR-006-01) - never point this at a non-loopback address.
const PORT = 8765;
const BASE_URL = `http://127.0.0.1:${PORT}`;

// T006-011 (Node local UI, Fastify, M4) is not implemented yet: running
// src/node/packages/lmcpc/src/host/main.ts just logs "not implemented yet" and exits(1).
// No webServer is wired here until that lands, because Playwright would fail the whole
// run (not just one test) trying to start a process that exits immediately.
// All tests in ./tests are test.fixme() for the same reason - see tests/status.spec.ts.
export default defineConfig({
  testDir: "./tests",
  reporter: "list",
  use: { baseURL: BASE_URL },
  projects: [{ name: "chromium", use: { ...devices["Desktop Chrome"] } }],
});
