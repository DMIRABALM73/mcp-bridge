import { readdirSync, readFileSync } from "node:fs";
import { join } from "node:path";
import type { EnginePlugin, EnginePluginFactory } from "../../../application/endpoints/engine-plugins/ports.js";
import type { EngineConnection } from "../../../domain/endpoints/engine-connections/engine-connection.js";
import { checkConnection, type EnginePluginSpec } from "../../../domain/endpoints/engine-plugins/engine-plugin-spec.js";
import { fail, ok, type Result } from "../../../shared-kernel/result.js";
import { readSpec } from "./engine-json-reader.js";
import { JsonLinesEnginePlugin } from "./json-lines-engine-plugin.js";
import { OpenAiCompatibleEnginePlugin } from "./openai-compatible-engine-plugin.js";

type Warn = (message: string) => void;
type Driver = (spec: EnginePluginSpec, connection: EngineConnection, warn?: Warn) => EnginePlugin;

// Drivers are registered here in code. A spec can only select one by id, so configuration never loads code.
const DRIVERS: ReadonlyMap<string, Driver> = new Map<string, Driver>([
  [OpenAiCompatibleEnginePlugin.DRIVER_ID, (spec, connection, warn) => new OpenAiCompatibleEnginePlugin(spec, connection, warn)],
  [JsonLinesEnginePlugin.DRIVER_ID, (spec, connection, warn) => new JsonLinesEnginePlugin(spec, connection, warn)],
]);

/** Resolves connection to plugin spec to driver (ADR 0018). */
export class SpecEnginePluginFactory implements EnginePluginFactory {
  constructor(
    private readonly specs: ReadonlyMap<string, EnginePluginSpec>,
    private readonly warn?: Warn,
  ) {}

  /** Loads every *.json plugin spec in a folder. One bad or duplicate spec fails the whole load. */
  static fromDirectory(directory: string, warn?: Warn): Result<SpecEnginePluginFactory> {
    let files: string[];
    try {
      files = readdirSync(directory).filter((f) => f.endsWith(".json")).sort();
    } catch {
      return fail("engine.plugin", `Plugin folder not found: ${directory}`);
    }
    const specs = new Map<string, EnginePluginSpec>();
    for (const file of files) {
      const spec = readSpec(readFileSync(join(directory, file), "utf8"));
      if (!spec.ok) return fail(spec.error.code, `${file}: ${spec.error.message}`);
      if (specs.has(spec.value.id)) return fail("engine.spec", `Plugin id '${spec.value.id}' is defined twice.`);
      specs.set(spec.value.id, spec.value);
    }
    return ok(new SpecEnginePluginFactory(specs, warn));
  }

  create(connection: EngineConnection): Result<EnginePlugin> {
    const spec = this.specs.get(connection.pluginId);
    if (!spec) return fail("engine.plugin", `No plugin spec with id '${connection.pluginId}'.`);
    const driver = DRIVERS.get(spec.driver);
    if (!driver) return fail("engine.driver", `Plugin '${spec.id}' asks for unknown driver '${spec.driver}'.`);
    const check = checkConnection(spec, connection);
    return check.ok ? ok(driver(spec, connection, this.warn)) : fail(check.error.code, check.error.message);
  }
}
