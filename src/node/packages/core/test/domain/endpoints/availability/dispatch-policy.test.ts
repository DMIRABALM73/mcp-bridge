import { describe, expect, it } from "vitest";
import { DispatchPolicy } from "../../../../src/domain/endpoints/availability/dispatch-policy.js";

const cloud = { enabled: true, kind: "openai-compatible" as const, baseUrl: "https://cloud.example/v1", apiKeyEnv: "CLOUD_LLM_KEY" };

describe("offline rule (spec 008)", () => {
  it.each([
    ["online", false, true, "runLocal"],
    ["offline", false, true, "runCloud"],
    ["offline", true, true, "failOffline"],
    ["offline", false, false, "failOffline"],
  ] as const)("%s localOnly=%s fallback=%s -> %s", (availability, localOnly, hasFallback, expected) => {
    expect(new DispatchPolicy(hasFallback ? cloud : undefined).decide(availability, localOnly)).toBe(expected);
  });

  it("retries an interrupted job once on cloud", () => {
    const p = new DispatchPolicy(cloud);
    expect(p.onInterrupted(false, 1)).toBe("runCloud");
    expect(p.onInterrupted(false, 2)).toBe("failOffline");
    expect(p.onInterrupted(true, 1)).toBe("failOffline");
  });
});
