import { mkdtempSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { afterAll, expect, it } from "vitest";
import { loadEnginePlugin } from "../src/index.js";

const plugins = fileURLToPath(new URL("../../../../../plugins/engines", import.meta.url));
const folder = mkdtempSync(join(tmpdir(), "mcpbridge-engine-"));
afterAll(() => rmSync(folder, { recursive: true, force: true }));

function connectionFile(engineUrl: string, extra: Record<string, unknown> = {}): string {
  const file = join(folder, "connection.json");
  writeFileSync(file, JSON.stringify({
    id: "llm-main", plugin: "openai-compatible", engineUrl, models: ["listed-model"], tools: ["chat"],
    limits: { maxConcurrent: 2, maxQueue: 32, maxRequestSeconds: 300 },
    ...extra,
  }));
  return file;
}

const load = (file: string, environment = "production") => {
  const warnings: string[] = [];
  return { result: loadEnginePlugin(file, plugins, (w) => warnings.push(w), environment), warnings };
};

it("loads a connection to a private-network engine and warns about plain http", () => {
  const { result, warnings } = load(connectionFile("http://192.168.1.5:8000"));
  expect([result.ok, warnings.length]).toEqual([true, 1]);
});

it("does not warn for plain http on loopback", () => expect(load(connectionFile("http://127.0.0.1:8000")).warnings).toEqual([]));

it("loads a public engine only with the opt-in, and warns about it", () => {
  const { result, warnings } = load(connectionFile("https://8.8.8.8", { allowNonPrivateAddresses: true }));
  expect([result.ok, warnings.length]).toEqual([true, 1]);
});

it.each([false, "true", 1])("refuses a public engine when the opt-in is %j", (value) =>
  expect(load(connectionFile("https://8.8.8.8", { allowNonPrivateAddresses: value })).result.ok).toBe(false));

it("refuses a connection to a public address", () =>
  expect(loadEnginePlugin(connectionFile("http://8.8.8.8:8000"), plugins)).toMatchObject({ ok: false, error: { code: "engine.address" } }));

it.each<[string, boolean]>([
  ["development", true],
  ["Development", true],
  ["production", false],
  ["staging", false],
  ["", false],
])("allows public plain http with the opt-in only in development: '%s'", (environment, allowed) => {
  const file = connectionFile("http://8.8.8.8:8000", { allowNonPrivateAddresses: true });
  expect(load(file, environment).result.ok).toBe(allowed);
});

it("reports a missing connection file", () =>
  expect(loadEnginePlugin(join(folder, "absent.json"), plugins)).toMatchObject({ ok: false, error: { code: "engine.connection" } }));
