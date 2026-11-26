// LC engine adapter (spec 008). One connection file selects one plugin spec (ADR 0018); the engine address
// is loopback or private network unless the connection opts in to more (ADR 0017). This package only composes.
import { readFileSync } from "node:fs";
import { fail, readConnection, SpecEnginePluginFactory, startWarnings, type EnginePlugin, type Result } from "@mcpbridge/core";

export function loadEnginePlugin(
  connectionFile: string,
  pluginFolder: string,
  warn: (message: string) => void = (message) => console.warn(`Warning: ${message}`),
  environment: string | undefined = process.env["NODE_ENV"],
): Result<EnginePlugin> {
  let json: string;
  try {
    json = readFileSync(connectionFile, "utf8");
  } catch {
    return fail("engine.connection", `Connection file not found: ${connectionFile}`);
  }
  // Only "development" relaxes anything; unset or unknown counts as production.
  const connection = readConnection(json, environment?.toLowerCase() === "development");
  if (!connection.ok) return connection;
  const factory = SpecEnginePluginFactory.fromDirectory(pluginFolder, warn);
  if (!factory.ok) return factory;
  const plugin = factory.value.create(connection.value);
  if (plugin.ok) startWarnings(connection.value).forEach(warn);
  return plugin;
}
