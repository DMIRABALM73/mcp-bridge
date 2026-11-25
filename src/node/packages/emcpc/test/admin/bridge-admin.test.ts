import { expect, it } from "vitest";
import { BridgeAdmin } from "../../src/admin/bridge-admin.js";

it("refuses to open without operator and MFA (FR-006-09)", async () => {
  await expect(BridgeAdmin.open({ operator: "", mfa: "" })).rejects.toThrow(/UNAUTHENTICATED/);
});
