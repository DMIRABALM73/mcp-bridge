import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";
import type { EnginePlugin } from "../../../../src/application/endpoints/engine-plugins/ports.js";
import type { EngineTool } from "../../../../src/domain/endpoints/engine-connections/engine-connection.js";
import { readConnection, readSpec } from "../../../../src/infrastructure/endpoints/engine-plugins/engine-json-reader.js";
import { SpecEnginePluginFactory } from "../../../../src/infrastructure/endpoints/engine-plugins/engine-plugin-factory.js";

const repository = (path: string) => fileURLToPath(new URL(`../../../../../../../../${path}`, import.meta.url));

type Case = { name: string; connection: string; tool: string; stream?: boolean; arguments?: unknown; body?: unknown; request?: unknown; result?: unknown; error?: string };
const vectors = JSON.parse(readFileSync(repository("testvectors/engine/plugin-calls.json"), "utf8")) as {
  connections: Record<string, unknown>;
  calls: Case[];
  replies: Case[];
};

function plugin(name: string): EnginePlugin {
  const factory = SpecEnginePluginFactory.fromDirectory(repository("plugins/engines"));
  const connection = readConnection(JSON.stringify(vectors.connections[name]));
  if (!factory.ok || !connection.ok) throw new Error("shipped specs or vector connections do not load");
  const created = factory.value.create(connection.value);
  if (!created.ok) throw new Error(created.error.message);
  return created.value;
}

// FR-008-13..20: the shipped plugin specs against the vectors shared with the C# stack.
describe("shared plugin vectors", () => {
  it.each(vectors.calls)("$name", (c) => {
    const plan = plugin(c.connection).createPlan(c.tool, c.arguments, c.stream ?? false);
    if (c.error) expect(plan).toMatchObject({ ok: false, error: { code: c.error } });
    else expect(plan).toEqual({ ok: true, value: { request: c.request } });
  });

  it.each(vectors.replies)("$name", (c) => {
    const reply = plugin(c.connection).readReply(c.tool as EngineTool, c.body);
    if (c.error) expect(reply).toMatchObject({ ok: false, error: { code: c.error } });
    else expect(reply).toEqual({ ok: true, value: c.result });
  });
});

// ADR 0018: a spec is data, validated fail-closed, and the factory resolves only built-in drivers.
const spec = () => ({
  id: "test-client", displayLabel: "Test", driver: "json-lines", supportsAbort: true,
  operations: { chat: { path: "/api/chat", result: { message: "message" } } } as Record<string, unknown>,
  parameters: { topK: { wire: "options.top_k", type: "integer", min: 1, appliesTo: ["chat"] } as Record<string, unknown> },
});
const connection = (change: Record<string, unknown> = {}) => {
  const read = readConnection(JSON.stringify({
    id: "c1", plugin: "test-client", engineUrl: "http://127.0.0.1:8000", models: ["m"], tools: ["chat"],
    limits: { maxConcurrent: 1, maxQueue: 0, maxRequestSeconds: 30 }, ...change,
  }));
  if (!read.ok) throw new Error(read.error.message);
  return read.value;
};
const factoryFor = (document: unknown) => {
  const read = readSpec(JSON.stringify(document));
  if (!read.ok) throw new Error(read.error.message);
  return new SpecEnginePluginFactory(new Map([[read.value.id, read.value]]));
};
const chat = { model: "m", messages: [{ role: "user", content: "x" }] };

describe("plugin specs", () => {
  it("accepts a valid spec", () => expect(readSpec(JSON.stringify(spec())).ok).toBe(true));

  it("needs only JSON for a new parameter", () => {
    const created = factoryFor(spec()).create(connection());
    const plan = created.ok ? created.value.createPlan("chat", { ...chat, options: { topK: 40 } }, false) : created;
    expect(plan).toMatchObject({ ok: true, value: { request: { body: { options: { top_k: 40 } } } } });
  });

  it.each<[string, (s: ReturnType<typeof spec>) => void]>([
    ["an absolute path to another host", (s) => (s.operations["chat"] = { path: "http://8.8.8.8/api/chat", result: { message: "message" } })],
    ["a scheme-relative path", (s) => (s.operations["chat"] = { path: "//other.host/api", result: { message: "message" } })],
    ["path traversal", (s) => (s.operations["chat"] = { path: "/api/../admin", result: { message: "message" } })],
    ["a path with a query", (s) => (s.operations["chat"] = { path: "/api/chat?x=1", result: { message: "message" } })],
    ["overwriting a driver field", (s) => (s.parameters.topK["wire"] = "model")],
    ["writing under a driver field", (s) => (s.parameters.topK["wire"] = "messages.role")],
    ["a prototype segment", (s) => (s.parameters.topK["wire"] = "options.__proto__")],
    ["an unknown parameter type", (s) => (s.parameters.topK["type"] = "object")],
    ["a default below the minimum", (s) => (s.parameters.topK["default"] = 0)],
    ["an unknown field", (s) => Object.assign(s, { loadModule: "evil.js" })],
    ["an unknown operation", (s) => (s.operations["pull"] = { path: "/api/pull", result: {} })],
    ["a missing required reply field", (s) => (s.operations["chat"] = { path: "/api/chat", result: {} })],
  ])("refuses %s", (_, change) => {
    const document = spec();
    change(document);
    expect(readSpec(JSON.stringify(document))).toMatchObject({ ok: false, error: { code: "engine.spec" } });
  });

  it("refuses an unknown driver and an unknown plugin", () => {
    expect(factoryFor({ ...spec(), driver: "./evil.js" }).create(connection())).toMatchObject({ ok: false, error: { code: "engine.driver" } });
    expect(factoryFor(spec()).create(connection({ plugin: "missing" }))).toMatchObject({ ok: false, error: { code: "engine.plugin" } });
  });

  it.each<[Record<string, unknown>]>([
    [{ tools: ["embed"] }],
    [{ limits: { maxConcurrent: 1, maxQueue: 0, maxRequestSeconds: 30, maxOutputTokens: 10 } }],
    [{ parameterDefaults: { unknown: 1 } }],
    [{ parameterDefaults: { topK: 0 } }],
  ])("refuses a connection the plugin cannot honour: %j", (change) => {
    expect(factoryFor(spec()).create(connection(change))).toMatchObject({ ok: false, error: { code: "engine.connection" } });
  });

  it("accepts a valid tuned default", () => expect(factoryFor(spec()).create(connection({ parameterDefaults: { topK: 1 } })).ok).toBe(true));

  it.each<[Record<string, number>, number]>([
    [{ topK: 40 }, 0],
    [{ maxOutputTokens: 100 }, 0],
    [{ maxOutputTokens: 101 }, 1],
    [{ topK: 0 }, 0],
  ])("warns only when a call is refused for exceeding a limit: %j", (options, expected) => {
    const document = spec();
    Object.assign(document.parameters, { maxOutputTokens: { wire: "options.limit", type: "integer", min: 1, appliesTo: ["chat"] } });
    const read = readSpec(JSON.stringify(document));
    if (!read.ok) throw new Error(read.error.message);
    const warnings: string[] = [];
    const factory = new SpecEnginePluginFactory(new Map([[read.value.id, read.value]]), (w) => warnings.push(w));
    const created = factory.create(connection({ limits: { maxConcurrent: 1, maxQueue: 0, maxRequestSeconds: 30, maxOutputTokens: 100 } }));
    if (!created.ok) throw new Error(created.error.message);

    created.value.createPlan("chat", { model: "m", messages: [{ role: "user", content: "private text" }], options }, false);

    const message = "Connection 'c1' refused a call: maxOutputTokens 101 is above this connection's limit of 100.";
    expect(warnings).toEqual(Array(expected).fill(message));
  });

  it("answers list_models from the connection when the client has no such operation", () => {
    const created = factoryFor(spec()).create(connection({ tools: ["list_models"] }));
    const plan = created.ok ? created.value.createPlan("list_models", {}, false) : created;
    expect(plan).toEqual({ ok: true, value: { localResult: { models: [{ name: "m" }] } } });
  });
});
