import { describe, expect, it } from "vitest";
import { IpApproval, pendingGate } from "../../../../src/domain/trust/ip-approvals/ip-approval.js";
import { IpPrefix } from "../../../../src/domain/trust/ip-approvals/ip-prefix.js";

const now = new Date("2026-11-25T12:00:00Z");
const day = 86_400_000;
const prefix = (t: string) => { const p = IpPrefix.parse(t); if (!p.ok) throw new Error(); return p.value; };

describe("IpApproval (FR-002-03..07)", () => {
  it("approves with expiry and a per-node wider prefix", () => {
    const a = IpApproval.request("ap_1", "home", prefix("2001:db8:abcd:1234::5"), now);
    expect(a.approve("op_1", now, 30 * day, prefix("2001:db8:abcd:1200::/56")).ok).toBe(true);
    expect(a.covers("home", "2001:db8:abcd:12aa::1")).toBe(true);
    expect(a.covers("other", "2001:db8:abcd:12aa::1")).toBe(false);
    expect(a.expiresAt?.getTime()).toBe(now.getTime() + 30 * day);
  });

  it("cannot be decided twice", () => {
    const a = IpApproval.request("ap_1", "home", prefix("10.0.0.1"), now);
    a.deny("op_1", now);
    expect(a.approve("op_2", now, day).ok).toBe(false);
  });

  it("pending gate enforces 4 / 256", () => {
    expect(pendingGate(0, 0)).toBe("admit");
    expect(pendingGate(4, 10)).toBe("refusePrefixFull");
    expect(pendingGate(0, 256)).toBe("refuseTotalFull");
  });
});
