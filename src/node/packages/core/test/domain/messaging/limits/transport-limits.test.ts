import { expect, it } from "vitest";
import { DEFAULT_LIMITS, negotiate, validate } from "../../../../src/domain/messaging/limits/transport-limits.js";

it("defaults are in range", () => expect(validate({ ...DEFAULT_LIMITS })).toEqual([]));

it("negotiation takes the minimum (FR-003-10)", () => {
  const eff = negotiate({ ...DEFAULT_LIMITS }, { ...DEFAULT_LIMITS, maxChunkBytes: 65_536, maxStreams: 16 });
  expect(eff.maxChunkBytes).toBe(65_536);
  expect(eff.maxStreams).toBe(16);
  expect(eff.maxFrameBytes).toBe(DEFAULT_LIMITS.maxFrameBytes);
});

it("reports out-of-range fields", () => expect(validate({ ...DEFAULT_LIMITS, heartbeatIntervalMs: 10 })).toContain("heartbeatIntervalMs"));
