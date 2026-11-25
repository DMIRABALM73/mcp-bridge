import { describe, expect, it } from "vitest";
import { IpPrefix } from "../../../../src/domain/trust/ip-approvals/ip-prefix.js";

describe("IpPrefix (FR-002-02)", () => {
  it.each([
    ["203.0.113.7", "203.0.113.7/32"],
    ["2001:db8:abcd:12:1:2:3:4", "2001:db8:abcd:12::/64"],
    ["::ffff:198.51.100.9", "198.51.100.9/32"],
  ])("normalises %s", (input, expected) => {
    const p = IpPrefix.parse(input);
    expect(p.ok && p.value.toString()).toBe(expected);
  });

  it("zeroes host bits and checks membership", () => {
    const p = IpPrefix.parse("2001:db8:abcd:1234::99/56");
    if (!p.ok) throw new Error(p.error.message);
    expect(p.value.toString()).toBe("2001:db8:abcd:1200::/56");
    expect(p.value.contains("2001:db8:abcd:12ff::1")).toBe(true);
    expect(p.value.contains("2001:db8:abcd:1300::1")).toBe(false);
  });

  it("rejects out-of-range lengths", () => expect(IpPrefix.parse("10.0.0.1/33").ok).toBe(false));
});
