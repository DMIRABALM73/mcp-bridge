/** The only four tools an engine connection can expose (spec 008, FR-008-01). Anything else is not a tool. */
export const ENGINE_TOOLS = ["chat", "generate", "embed", "list_models"] as const;

export type EngineTool = (typeof ENGINE_TOOLS)[number];

export const isEngineTool = (name: unknown): name is EngineTool => ENGINE_TOOLS.includes(name as EngineTool);

export interface EngineLimits {
  readonly maxConcurrent: number;
  readonly maxQueue: number;
  readonly maxRequestSeconds: number;
  readonly maxContextTokens?: number;
  readonly maxOutputTokens?: number;
}

export type ParameterValue = number | boolean | string;

/** One engine instance, bound to exactly one plugin spec (ADR 0018). */
export interface EngineConnection {
  readonly id: string;
  readonly pluginId: string;
  readonly engineUrl: URL;
  readonly models: readonly string[];
  readonly tools: ReadonlySet<EngineTool>;
  readonly limits: EngineLimits;
  readonly parameterDefaults: ReadonlyMap<string, ParameterValue>;
  readonly allowNonPrivateAddresses: boolean;
  /** From the process environment, never from the connection document. */
  readonly development: boolean;
}

/** What an operator should be told when the adapter starts (ADR 0017). */
export function startWarnings(connection: EngineConnection): string[] {
  const warnings: string[] = [];
  if (connection.allowNonPrivateAddresses) {
    warnings.push(`Connection '${connection.id}' may reach addresses outside loopback and private networks (allowNonPrivateAddresses).`);
  }
  const host = connection.engineUrl.hostname;
  const isLoopback = host === "localhost" || host === "[::1]" || /^127(\.\d{1,3}){3}$/.test(host);
  if (connection.development && connection.engineUrl.protocol === "http:" && !isLoopback) {
    warnings.push(`Connection '${connection.id}' runs in a development environment: plain http is not limited to the local network.`);
  }
  if (connection.engineUrl.protocol === "http:" && !isLoopback) {
    warnings.push(`Connection '${connection.id}' uses plain http beyond loopback: prompts and answers cross the network unencrypted.`);
  }
  return warnings;
}
