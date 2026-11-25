import { fail, ok, type Result } from "@mcpbridge/core";

export type ToolName = "chat" | "generate" | "embed" | "list_models";

export interface AdapterConfig {
  ollamaUrl: string;
  models: string[];
  tools: ToolName[];
  maxConcurrent: number;
  maxQueue: number;
  numCtxMax: number;
}

const MANAGEMENT = new Set(["pull", "push", "create", "copy", "delete"]);

/** Allowlist checks before any call reaches Ollama (spec 008, FR-008-01..03, 06). */
export function checkToolCall(cfg: AdapterConfig, tool: string, args: { model?: string; options?: { num_ctx?: number } }): Result<void> {
  if (!isLoopback(cfg.ollamaUrl)) return fail("adapter.engine_url", "Ollama must be on a loopback address.");
  if (MANAGEMENT.has(tool)) return fail("adapter.management", `Management call '${tool}' is never reachable through the bridge.`);
  if (!cfg.tools.includes(tool as ToolName)) return fail("adapter.tool", `Tool '${tool}' is not enabled.`);
  if (tool !== "list_models" && (!args.model || !cfg.models.includes(args.model))) return fail("adapter.model", `Model '${args.model}' is not listed.`);
  if ((args.options?.num_ctx ?? 0) > cfg.numCtxMax) return fail("adapter.num_ctx", `num_ctx above ${cfg.numCtxMax}.`);
  return ok(undefined);
}

function isLoopback(url: string): boolean {
  try {
    const host = new URL(url).hostname;
    return host === "127.0.0.1" || host === "localhost" || host === "[::1]";
  } catch {
    return false;
  }
}
