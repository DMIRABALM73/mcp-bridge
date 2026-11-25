import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { expect, it } from "vitest";
import { crc32c } from "../../../src/infrastructure/integrity/crc32c.js";

interface Vector { name: string; input_hex: string; expected: string }
const file = fileURLToPath(new URL("../../../../../../../testvectors/crc32c/basic.json", import.meta.url));
const vectors = JSON.parse(readFileSync(file, "utf8")) as Vector[];

it.each(vectors)("shared vector $name", (v) => {
  expect(crc32c(Buffer.from(v.input_hex, "hex")).toString(16).padStart(8, "0")).toBe(v.expected);
});

it("continues over chunks", () => {
  const data = Buffer.from("123456789");
  expect(crc32c(data.subarray(4), crc32c(data.subarray(0, 4)))).toBe(crc32c(data));
});
