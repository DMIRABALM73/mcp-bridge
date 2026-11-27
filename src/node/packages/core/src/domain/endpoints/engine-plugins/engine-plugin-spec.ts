import { fail, ok, type Result } from "../../../shared-kernel/result.js";
import { isEngineTool, type EngineConnection, type EngineLimits, type EngineTool, type ParameterValue } from "../engine-connections/engine-connection.js";

export type ParameterType = "integer" | "number" | "boolean" | "string";

export interface EngineOperation {
  readonly path: string;
  readonly result: ReadonlyMap<string, string>;
}

/** A tunable parameter: a neutral name mapped to an engine field, with its type and bounds. */
export interface EngineParameter {
  readonly wire: string;
  readonly type: ParameterType;
  readonly appliesTo: ReadonlySet<EngineTool>;
  readonly min?: number;
  readonly max?: number;
  readonly default?: ParameterValue;
  readonly allowed?: readonly string[];
  readonly callerSettable: boolean;
}

/** What one compatible client supports and how it is tuned (ADR 0018). Data only, never code. */
export interface EnginePluginSpec {
  readonly id: string;
  readonly displayLabel: string;
  readonly driver: string;
  readonly supportsAbort: boolean;
  readonly operations: ReadonlyMap<EngineTool, EngineOperation>;
  readonly parameters: ReadonlyMap<string, EngineParameter>;
}

export interface EngineFieldValue {
  readonly wire: string;
  readonly value: ParameterValue;
}

const MAX_CONTEXT = "maxContextTokens";
const MAX_OUTPUT = "maxOutputTokens";
const MAX_TEXT_LENGTH = 256;
// Fields the driver builds itself; a spec must not be able to overwrite them.
const DRIVER_FIELDS = ["model", "messages", "prompt", "input", "stream"];
const UNSAFE_SEGMENTS = ["__proto__", "prototype", "constructor"];
const ID = /^[a-z0-9][a-z0-9.-]{0,63}$/;
const PARAMETER_NAME = /^[a-z][A-Za-z0-9]{0,63}$/;
const PATH = /^\/(?!\/)[A-Za-z0-9._~/-]*$/;
const WIRE = /^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*$/;
const REQUIRED_RESULT: Record<EngineTool, string> = { chat: "message", generate: "text", embed: "embeddings", list_models: "models" };

export function validateSpec(spec: EnginePluginSpec): Result<EnginePluginSpec> {
  const invalid = (message: string) => fail<EnginePluginSpec>("engine.spec", message);
  if (!ID.test(spec.id) || !spec.displayLabel || spec.operations.size === 0) {
    return invalid("A plugin spec needs a valid id, a display label and at least one operation.");
  }
  for (const [tool, operation] of spec.operations) {
    if (!PATH.test(operation.path) || operation.path.split("/").includes("..")) {
      return invalid(`Operation path '${operation.path}' must be a plain relative path.`);
    }
    const required = REQUIRED_RESULT[tool];
    const extra = [...operation.result.keys()].some((k) => k !== required && k !== "inputTokens" && k !== "outputTokens");
    if (!operation.result.has(required) || extra) {
      return invalid(`Operation '${tool}' must map '${required}', plus only inputTokens and outputTokens.`);
    }
  }
  const wires: string[] = [];
  for (const [name, parameter] of spec.parameters) {
    const segments = parameter.wire.split(".");
    if (!PARAMETER_NAME.test(name) || !WIRE.test(parameter.wire) || DRIVER_FIELDS.includes(segments[0]!) || segments.some((s) => UNSAFE_SEGMENTS.includes(s))) {
      return invalid(`Parameter '${name}' has an invalid name or target field.`);
    }
    if (wires.some((w) => w === parameter.wire || w.startsWith(`${parameter.wire}.`) || parameter.wire.startsWith(`${w}.`))) {
      return invalid(`Parameter '${name}' writes the same target field as another parameter.`);
    }
    wires.push(parameter.wire);
    if (parameter.appliesTo.size === 0 || ((name === MAX_CONTEXT || name === MAX_OUTPUT) && parameter.type !== "integer")) {
      return invalid(`Parameter '${name}' needs a tool to apply to; token limits must be integers.`);
    }
    if (parameter.default !== undefined && !satisfies(parameter, parameter.default)) {
      return invalid(`The default of parameter '${name}' breaks its own rules.`);
    }
  }
  return ok(spec);
}

/** Checks that a connection only asks for what this client supports and can enforce. */
export function checkConnection(spec: EnginePluginSpec, connection: EngineConnection): Result<void> {
  const invalid = (message: string) => fail<void>("engine.connection", message);
  // list_models can always be answered from the connection's own model list.
  if ([...connection.tools].some((t) => t !== "list_models" && !spec.operations.has(t))) {
    return invalid(`Plugin '${spec.id}' does not support every enabled tool.`);
  }
  for (const name of [MAX_CONTEXT, MAX_OUTPUT]) {
    if (capFor(name, connection.limits) !== undefined && !spec.parameters.has(name)) {
      return invalid(`Plugin '${spec.id}' cannot enforce the ${name} limit.`);
    }
  }
  for (const [name, value] of connection.parameterDefaults) {
    const parameter = spec.parameters.get(name);
    if (!parameter || !satisfies(parameter, value) || exceedsCap(name, value, connection.limits)) {
      return invalid(`Tuned default '${name}' is not valid for plugin '${spec.id}'.`);
    }
  }
  return ok(undefined);
}

/**
 * Turns a caller's neutral options into engine fields. A caller's value wins over the connection's
 * tuned default, which wins over the spec default. An output cap is always sent, so output stays bounded.
 */
export function resolveParameters(
  spec: EnginePluginSpec,
  tool: EngineTool,
  requested: ReadonlyMap<string, ParameterValue>,
  connection: EngineConnection,
): Result<EngineFieldValue[]> {
  for (const [name, value] of requested) {
    const parameter = spec.parameters.get(name);
    if (!parameter || !parameter.callerSettable || !parameter.appliesTo.has(tool)) return fail("engine.parameter", `Parameter '${name}' is not available here.`);
    if (!satisfies(parameter, value)) return fail("engine.parameter", `Parameter '${name}' has the wrong type or is out of bounds.`);
    if (exceedsCap(name, value, connection.limits)) return fail("engine.limit", `${name} ${value} is above this connection's limit of ${capFor(name, connection.limits)}.`);
  }
  const fields: EngineFieldValue[] = [];
  for (const [name, parameter] of spec.parameters) {
    if (!parameter.appliesTo.has(tool)) continue;
    const cap = capFor(name, connection.limits);
    let value = requested.get(name) ?? connection.parameterDefaults.get(name) ?? parameter.default;
    if (value !== undefined && cap !== undefined && exceedsCap(name, value, connection.limits)) value = cap;
    if (value === undefined && name === MAX_OUTPUT) value = cap;
    if (value !== undefined) fields.push({ wire: parameter.wire, value });
  }
  return ok(fields);
}

function capFor(name: string, limits: EngineLimits): number | undefined {
  return name === MAX_CONTEXT ? limits.maxContextTokens : name === MAX_OUTPUT ? limits.maxOutputTokens : undefined;
}

function exceedsCap(name: string, value: ParameterValue, limits: EngineLimits): boolean {
  const cap = capFor(name, limits);
  return cap !== undefined && typeof value === "number" && value > cap;
}

function satisfies(parameter: EngineParameter, value: ParameterValue): boolean {
  if (typeof value === "number") {
    const typed = parameter.type === "integer" ? Number.isInteger(value) : parameter.type === "number" && Number.isFinite(value);
    return typed && !(parameter.min !== undefined && value < parameter.min) && !(parameter.max !== undefined && value > parameter.max);
  }
  if (typeof value === "boolean") return parameter.type === "boolean";
  return parameter.type === "string" && value.length <= MAX_TEXT_LENGTH && (parameter.allowed?.includes(value) ?? true);
}

