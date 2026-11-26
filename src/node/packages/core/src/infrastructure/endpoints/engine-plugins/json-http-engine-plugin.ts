import type { EnginePlan, EnginePlugin, EngineStreamFraming } from "../../../application/endpoints/engine-plugins/ports.js";
import { isEngineTool, type EngineConnection, type EngineTool, type ParameterValue } from "../../../domain/endpoints/engine-connections/engine-connection.js";
import { resolveParameters, type EnginePluginSpec } from "../../../domain/endpoints/engine-plugins/engine-plugin-spec.js";
import { fail, ok, type Result } from "../../../shared-kernel/result.js";

const ROLES = ["system", "user", "assistant"];
const BODY_FIELD: Record<EngineTool, string | undefined> = { chat: "messages", generate: "prompt", embed: "input", list_models: undefined };

const isObject = (v: unknown): v is Record<string, unknown> => typeof v === "object" && v !== null && !Array.isArray(v);
const isText = (v: unknown): v is string => typeof v === "string";
const modelList = (models: readonly string[]) => ({ models: models.map((name) => ({ name })) });
const badArguments = <T>(message: string) => fail<T>("engine.arguments", message);
const badReply = <T>() => fail<T>("engine.reply", "The engine reply does not match the plugin spec.");

// Text messages only: any other field would reach the engine unchecked, so it is refused.
const isMessage = (m: unknown) => isObject(m) && Object.keys(m).length === 2 && ROLES.includes(m["role"] as string) && isText(m["content"]);

function isValidContent(tool: EngineTool, content: unknown): boolean {
  if (tool === "chat") return Array.isArray(content) && content.length > 0 && content.every(isMessage);
  if (tool === "generate") return isText(content);
  return isText(content) || (Array.isArray(content) && content.length > 0 && content.every(isText));
}

/**
 * Shared behaviour of drivers for JSON-over-HTTP engines. Request fields and reply paths come from the
 * plugin spec; a driver adds what its wire format needs.
 */
export abstract class JsonHttpEnginePlugin implements EnginePlugin {
  abstract readonly streamFraming: EngineStreamFraming;

  constructor(
    private readonly spec: EnginePluginSpec,
    readonly connection: EngineConnection,
    private readonly warn: (message: string) => void = () => {},
  ) {}

  get supportsAbort(): boolean {
    return this.spec.supportsAbort;
  }

  createPlan(toolName: string, args: unknown, stream: boolean): Result<EnginePlan> {
    if (!isEngineTool(toolName) || !this.connection.tools.has(toolName)) return fail("engine.tool", `Tool '${toolName}' is not enabled.`);
    const tool = toolName;
    const bodyField = BODY_FIELD[tool];
    const accepted = bodyField === undefined ? [] : tool === "embed" ? ["model", bodyField] : ["model", bodyField, "options"];
    if (!isObject(args) || Object.keys(args).some((k) => !accepted.includes(k))) return badArguments("The call has arguments this tool does not accept.");

    if (bodyField === undefined) {
      const listing = this.spec.operations.get(tool);
      return ok(listing ? { request: { method: "GET", path: listing.path } } : { localResult: modelList(this.connection.models) });
    }

    const model = args["model"];
    if (!isText(model) || !this.connection.models.includes(model)) return fail("engine.model", "The model is not listed for this connection.");
    const content = args[bodyField];
    if (!isValidContent(tool, content)) return badArguments(`'${bodyField}' is missing or has the wrong shape.`);

    const options = Object.hasOwn(args, "options") ? args["options"] : {};
    if (!isObject(options)) return badArguments("'options' must be an object.");
    const requested = new Map<string, ParameterValue>();
    for (const [name, value] of Object.entries(options)) {
      if (!["number", "boolean", "string"].includes(typeof value)) return fail("engine.parameter", `Option '${name}' must be a single scalar value.`);
      requested.set(name, value as ParameterValue);
    }
    const fields = resolveParameters(this.spec, tool, requested, this.connection);
    if (!fields.ok) {
      // The limit message holds only the parameter name and two numbers, never message content (FR-008-06).
      if (fields.error.code === "engine.limit") this.warn(`Connection '${this.connection.id}' refused a call: ${fields.error.message}`);
      return fields;
    }

    const body: Record<string, unknown> = { model, [bodyField]: structuredClone(content) };
    if (tool === "chat" || tool === "generate") body["stream"] = stream;
    // validateSpec has already refused prototype segments and driver-owned fields.
    for (const { wire, value } of fields.value) {
      const segments = wire.split(".");
      let target = body;
      for (const segment of segments.slice(0, -1)) {
        if (!Object.hasOwn(target, segment)) target[segment] = {};
        target = target[segment] as Record<string, unknown>;
      }
      target[segments.at(-1)!] = value;
    }
    return ok({ request: { method: "POST", path: this.spec.operations.get(tool)!.path, body } });
  }

  readReply(tool: EngineTool, body: unknown): Result<Record<string, unknown>> {
    const operation = this.spec.operations.get(tool);
    if (!operation) return badReply();
    const result: Record<string, unknown> = {};
    for (const [name, path] of operation.result) {
      const found = select(body, path.split("."));
      if (found === undefined) {
        if (name === "inputTokens" || name === "outputTokens") continue;
        return badReply();
      }
      const mapped = this.map(name, found);
      if (mapped === undefined) return badReply();
      result[name] = mapped;
    }
    return ok(result);
  }

  private map(name: string, found: unknown): unknown {
    switch (name) {
      case "message":
        return isObject(found) && isText(found["role"]) && isText(found["content"]) ? { role: found["role"], content: found["content"] } : undefined;
      case "text":
        return isText(found) ? found : undefined;
      case "embeddings":
        return Array.isArray(found) && found.every((v) => Array.isArray(v) && v.every((n) => typeof n === "number")) ? found : undefined;
      case "models":
        return Array.isArray(found) && found.every(isText) ? modelList(this.connection.models.filter((m) => found.includes(m))).models : undefined;
      default:
        return typeof found === "number" ? found : undefined;
    }
  }
}

/** Follows a dot path over own properties; a number indexes an array and '*' maps over every element. */
function select(value: unknown, path: readonly string[]): unknown {
  const [segment, ...rest] = path;
  if (segment === undefined) return value;
  if (segment === "*") {
    if (!Array.isArray(value)) return undefined;
    const all = value.map((item) => select(item, rest));
    return all.includes(undefined) ? undefined : all;
  }
  if (Array.isArray(value)) return /^\d+$/.test(segment) ? select(value[Number(segment)], rest) : undefined;
  return isObject(value) && Object.hasOwn(value, segment) ? select(value[segment], rest) : undefined;
}
