import { expect, it } from "vitest";
import { checkToolCall, type AdapterConfig } from "../src/tools.js";

const cfg: AdapterConfig = {
  ollamaUrl: "http://127.0.0.1:11434",
  models: ["qwen2.5:14b"],
  tools: ["chat", "generate", "embed", "list_models"],
  maxConcurrent: 2,
  maxQueue: 32,
  numCtxMax: 8192,
};

it("allows listed models and tools", () => expect(checkToolCall(cfg, "chat", { model: "qwen2.5:14b" }).ok).toBe(true));
it("refuses unlisted models", () => expect(checkToolCall(cfg, "chat", { model: "other" }).ok).toBe(false));
it("never allows management calls", () => expect(checkToolCall(cfg, "pull", { model: "qwen2.5:14b" }).ok).toBe(false));
it("caps context", () => expect(checkToolCall(cfg, "chat", { model: "qwen2.5:14b", options: { num_ctx: 32768 } }).ok).toBe(false));
it("refuses a non-loopback engine URL", () => expect(checkToolCall({ ...cfg, ollamaUrl: "http://192.168.1.5:11434" }, "chat", { model: "qwen2.5:14b" }).ok).toBe(false));
