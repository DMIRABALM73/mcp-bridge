import { expect, it } from "vitest";
import { approvePrefix } from "../../../../../src/application/trust/ip-approvals/approve-prefix/approve-prefix.js";
import { IpApproval } from "../../../../../src/domain/trust/ip-approvals/ip-approval.js";
import { IpPrefix } from "../../../../../src/domain/trust/ip-approvals/ip-prefix.js";

it("approves a wider prefix and writes one audit entry", async () => {
  const now = new Date("2026-11-25T12:00:00Z");
  const p = IpPrefix.parse("2001:db8:abcd:1234::5");
  if (!p.ok) throw new Error();
  const item = IpApproval.request("ap_1", "home", p.value, now);
  const audit: string[] = [];
  const res = await approvePrefix(
    { itemId: "ap_1", operator: "op_1", from: "cli", prefixLen: 56 },
    {
      approvals: { find: async (id) => (id === "ap_1" ? item : undefined), listPending: async () => [], save: async () => {} },
      audit: { record: async (e) => void audit.push(`${e.operator}:${e.action}:${e.target}`) },
      clock: { now: () => now },
      approvalTtlMs: 30 * 86_400_000,
    },
  );
  expect(res.ok).toBe(true);
  expect(item.prefix.toString()).toBe("2001:db8:abcd:1200::/56");
  expect(audit).toHaveLength(1);
});
