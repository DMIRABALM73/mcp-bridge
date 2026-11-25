import { test, expect } from "@playwright/test";

// Node LMCPC local UI (spec 006, FR-006-10, T006-011). Mirrors
// ../../connector-host/tests/status.spec.ts one-for-one; un-fixme once the Fastify UI
// lands in src/node/packages/lmcpc/src/host/ui/ and a webServer is wired in
// playwright.config.ts the same way connector-host's config does.
test.describe("LMCPC local UI (Node) - status", () => {
  test.fixme(true, "T006-011: Node local UI not implemented yet (M4)");

  test("serves the status page on loopback", async ({ page }) => {
    await page.goto("/");
    await expect(page).toHaveTitle("MCP Bridge connector");
    await expect(page.locator("h1")).toHaveText("MCP Bridge connector");
  });

  test("renders live status fetched from /api/status", async ({ page }) => {
    await page.goto("/");
    const status = page.locator("#s");
    await expect(status).toContainText('"role": "lmcpc"');
    await expect(status).toContainText('"state": "Connecting"');
  });

  test("/api/status responds with the current role and state", async ({ request }) => {
    const res = await request.get("/api/status");
    expect(res.ok()).toBeTruthy();
    expect(await res.json()).toMatchObject({ role: "lmcpc", state: "Connecting", endpoints: [] });
  });
});
