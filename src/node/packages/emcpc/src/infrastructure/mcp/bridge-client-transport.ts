import type { Transport } from "@modelcontextprotocol/sdk/shared/transport.js";
import type { JSONRPCMessage } from "@modelcontextprotocol/sdk/types.js";

export interface BridgeClientTransportOptions {
  /** Path to the node config JSON (keys path, bridge URL or in-process bridge, limits). */
  config: string;
  /** Endpoint id or alias to open a session to. */
  endpoint: string;
  /** Called when the endpoint goes offline (dispatch policy, spec 008). */
  onOffline?: (endpoint: string) => void;
}

/**
 * In-process MCP transport for Node sites (spec 005, US2; contract in specs/005-mcp-binding/contracts).
 * Skeleton: the session, sealing and worker link land with tasks T005-007 and T009-005.
 */
export class BridgeClientTransport implements Transport {
  onmessage?: (message: JSONRPCMessage) => void;
  onerror?: (error: Error) => void;
  onclose?: () => void;
  channelName: string | undefined;

  constructor(readonly options: BridgeClientTransportOptions) {}

  async start(): Promise<void> {
    throw new Error(`BridgeClientTransport.start: not implemented (endpoint ${this.options.endpoint}); see specs/005-mcp-binding/tasks.md`);
  }

  async send(_message: JSONRPCMessage): Promise<void> {
    throw new Error("BridgeClientTransport.send: not implemented");
  }

  async close(): Promise<void> {
    this.onclose?.();
  }
}
