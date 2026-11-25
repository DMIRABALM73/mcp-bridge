// Contract: in-process Node transport for the EMCPC (implements the MCP SDK Transport interface).
import type { Transport } from "@modelcontextprotocol/sdk/shared/transport.js";

export interface BridgeClientTransportOptions {
  /** Path to the node config JSON (keys path, bridge URL or in-process bridge, limits). */
  config: string;
  /** Endpoint id or alias to open a session to. */
  endpoint: string;
  /** Called when the endpoint goes offline; used by the dispatch policy (feature 008). */
  onOffline?: (endpoint: string) => void;
}

export declare class BridgeClientTransport implements Transport {
  constructor(options: BridgeClientTransportOptions);
  start(): Promise<void>;
  send(message: import("@modelcontextprotocol/sdk/types.js").JSONRPCMessage): Promise<void>;
  close(): Promise<void>;
  onmessage?: (message: import("@modelcontextprotocol/sdk/types.js").JSONRPCMessage) => void;
  onerror?: (error: Error) => void;
  onclose?: () => void;
  /** Per-session channel name, e.g. "EMCH-K3QF7Z2A". */
  readonly channelName: string | undefined;
}
