import type { EngineConnection, EngineTool } from "../../../domain/endpoints/engine-connections/engine-connection.js";
import type { Result } from "../../../shared-kernel/result.js";

/** How an engine frames a streamed reply. */
export type EngineStreamFraming = "server-sent-events" | "json-lines";

/** A request to send to the engine. `path` is relative to the connection's engine URL. */
export interface EngineRequest {
  readonly method: "GET" | "POST";
  readonly path: string;
  readonly body?: Record<string, unknown>;
}

/** Either a request for the engine, or a result the adapter can give without calling it. */
export type EnginePlan = { readonly request: EngineRequest } | { readonly localResult: Record<string, unknown> };

/**
 * The contract between the engine adapter and one compatible client (ADR 0018). An instance is bound to
 * one connection. Tool names, arguments and results are neutral; the plugin translates them.
 */
export interface EnginePlugin {
  readonly connection: EngineConnection;
  readonly streamFraming: EngineStreamFraming;
  readonly supportsAbort: boolean;
  createPlan(toolName: string, args: unknown, stream: boolean): Result<EnginePlan>;
  /** Reads a complete (not streamed) engine reply. Streamed chunks are task T008-004. */
  readReply(tool: EngineTool, body: unknown): Result<Record<string, unknown>>;
}

/** Resolves a connection to its plugin spec and driver. */
export interface EnginePluginFactory {
  create(connection: EngineConnection): Result<EnginePlugin>;
}
