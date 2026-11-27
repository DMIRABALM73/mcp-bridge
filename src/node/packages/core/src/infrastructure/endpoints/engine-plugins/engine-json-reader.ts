import { parseEngineUrl } from "../../../domain/endpoints/engine-connections/engine-address-policy.js";
import { isEngineTool, type EngineConnection, type EngineTool, type ParameterValue } from "../../../domain/endpoints/engine-connections/engine-connection.js";
import { validateSpec, type EngineOperation, type EngineParameter, type EnginePluginSpec, type ParameterType } from "../../../domain/endpoints/engine-plugins/engine-plugin-spec.js";
import { fail, ok, type Result } from "../../../shared-kernel/result.js";

// Strict readers for plugin specs and connections: unknown fields and wrong types are errors.
// JSON.parse keeps the last of two duplicate keys; the C# reader refuses duplicates (spec 008, Open questions).

type Check = (value: unknown) => boolean;
const isObject = (v: unknown): v is Record<string, unknown> => typeof v === "object" && v !== null && !Array.isArray(v);
const isText: Check = (v) => typeof v === "string";
const isNumber: Check = (v) => typeof v === "number";
const isBool: Check = (v) => typeof v === "boolean";
const isScalar = (v: unknown): v is ParameterValue => isText(v) || isNumber(v) || isBool(v);
const isTextList: Check = (v) => Array.isArray(v) && v.every(isText);
const isTextMap: Check = (v) => isObject(v) && Object.values(v).every(isText);
const isCount = (min: number): Check => (v) => Number.isInteger(v) && (v as number) >= min;
const PARAMETER_TYPES = ["integer", "number", "boolean", "string"];

/** True when every required key is present, every key is known and every value passes its check. */
function shaped(value: unknown, required: Record<string, Check>, optional: Record<string, Check> = {}): value is Record<string, unknown> {
  if (!isObject(value)) return false;
  const known = new Map([...Object.entries(required), ...Object.entries(optional)]);
  return Object.keys(required).every((k) => Object.hasOwn(value, k)) && Object.entries(value).every(([k, v]) => known.get(k)?.(v) === true);
}

function parseJson(text: string): unknown {
  try {
    return JSON.parse(text) as unknown;
  } catch {
    return undefined;
  }
}

function toolSet(names: readonly string[]): Set<EngineTool> | undefined {
  return names.every(isEngineTool) ? new Set(names as EngineTool[]) : undefined;
}

export function readSpec(json: string): Result<EnginePluginSpec> {
  const invalid = (message: string) => fail<EnginePluginSpec>("engine.spec", message);
  const dto = parseJson(json);
  if (!shaped(dto, { id: isText, displayLabel: isText, driver: isText, supportsAbort: isBool, operations: isObject }, { $schema: isText, parameters: isObject })) {
    return invalid("The plugin spec has missing, unknown or wrongly typed fields.");
  }
  const operations = new Map<EngineTool, EngineOperation>();
  for (const [name, operation] of Object.entries(dto["operations"] as Record<string, unknown>)) {
    if (!isEngineTool(name) || !shaped(operation, { path: isText, result: isTextMap })) return invalid(`Operation '${name}' is not valid.`);
    operations.set(name, { path: operation["path"] as string, result: new Map(Object.entries(operation["result"] as Record<string, string>)) });
  }
  const parameters = new Map<string, EngineParameter>();
  for (const [name, raw] of Object.entries((dto["parameters"] ?? {}) as Record<string, unknown>)) {
    if (!shaped(raw, { wire: isText, type: (v) => PARAMETER_TYPES.includes(v as string), appliesTo: isTextList }, { min: isNumber, max: isNumber, default: isScalar, allowed: isTextList, callerSettable: isBool })) {
      return invalid(`Parameter '${name}' has missing, unknown or wrongly typed fields.`);
    }
    const appliesTo = toolSet(raw["appliesTo"] as string[]);
    if (!appliesTo) return invalid(`Parameter '${name}' names an unknown tool.`);
    const { wire, type, min, max, allowed, callerSettable } = raw as { wire: string; type: ParameterType; min?: number; max?: number; allowed?: string[]; callerSettable?: boolean };
    const fallback = raw["default"] as ParameterValue | undefined;
    parameters.set(name, {
      wire, type, appliesTo, callerSettable: callerSettable ?? true,
      ...(min !== undefined && { min }), ...(max !== undefined && { max }),
      ...(fallback !== undefined && { default: fallback }), ...(allowed !== undefined && { allowed }),
    });
  }
  const { id, displayLabel, driver, supportsAbort } = dto as { id: string; displayLabel: string; driver: string; supportsAbort: boolean };
  return validateSpec({ id, displayLabel, driver, supportsAbort, operations, parameters });
}

export function readConnection(json: string, development = false): Result<EngineConnection> {
  const invalid = () => fail<EngineConnection>("engine.connection", "A connection needs an id, listed models, known tools and positive limits.");
  const dto = parseJson(json);
  if (!shaped(dto, { id: (v) => isText(v) && v !== "", plugin: isText, engineUrl: isText, models: isTextList, tools: isTextList, limits: isObject }, { parameterDefaults: isObject, allowNonPrivateAddresses: isBool })) {
    return invalid();
  }
  const limits = dto["limits"];
  if (!shaped(limits, { maxConcurrent: isCount(1), maxQueue: isCount(0), maxRequestSeconds: isCount(1) }, { maxContextTokens: isCount(1), maxOutputTokens: isCount(1) })) {
    return invalid();
  }
  const allowNonPrivateAddresses = dto["allowNonPrivateAddresses"] === true;
  const url = parseEngineUrl(dto["engineUrl"] as string, allowNonPrivateAddresses, development);
  if (!url.ok) return fail(url.error.code, url.error.message);
  const models = dto["models"] as string[];
  const tools = toolSet(dto["tools"] as string[]);
  const defaults = Object.entries((dto["parameterDefaults"] ?? {}) as Record<string, unknown>);
  if (!tools || tools.size === 0 || models.length === 0 || models.includes("") || !defaults.every(([, v]) => isScalar(v))) return invalid();
  return ok({
    id: dto["id"] as string,
    pluginId: dto["plugin"] as string,
    engineUrl: url.value,
    models,
    tools,
    limits: limits as unknown as EngineConnection["limits"],
    parameterDefaults: new Map(defaults as [string, ParameterValue][]),
    allowNonPrivateAddresses,
    development,
  });
}
