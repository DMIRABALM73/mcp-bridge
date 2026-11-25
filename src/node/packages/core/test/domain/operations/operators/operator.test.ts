import { expect, it } from "vitest";
import { can } from "../../../../src/domain/operations/operators/operator.js";

it("applies the role table (spec 006)", () => {
  expect(can("auditor", "readAudit")).toBe(true);
  expect(can("auditor", "decideIpPrefix")).toBe(false);
  expect(can("approver", "decideTrustWarning")).toBe(true);
  expect(can("approver", "issueKey")).toBe(false);
  expect(can("admin", "setFallback")).toBe(true);
});
