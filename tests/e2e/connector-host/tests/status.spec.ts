import { test, expect } from "@playwright/test";

// Connector.Host local UI (spec 006, FR-006-10). M1 scope is this read-only status page;
// full screens (Approvals, Keys, Endpoints, Logs, Settings) and TOTP login arrive with
// T006-012 (M4) - extend this file as each screen lands instead of adding new ones.
test.describe("LMCPC local UI - status", () => {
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

  test("/api/approvals answers for the operator Approvals screen", async ({ request }) => {
    const res = await request.get("/api/approvals");
    expect(res.ok()).toBeTruthy();
  });
});
