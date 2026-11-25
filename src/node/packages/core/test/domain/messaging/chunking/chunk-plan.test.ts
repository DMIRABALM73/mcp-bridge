import { expect, it } from "vitest";
import { paddedLength, splitChunks } from "../../../../src/domain/messaging/chunking/chunk-plan.js";

it("splits and pads", () => {
  expect(splitChunks(10, 4).map((s) => s.length)).toEqual([4, 4, 2]);
  expect([1, 256, 257].map(paddedLength)).toEqual([256, 256, 512]);
});
