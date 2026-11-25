// Contract: BridgeAdmin TypeScript command API (external side, in @mcpbridge/emcpc/admin).
export type Role = "auditor" | "approver" | "admin";
export interface OperatorSession { operator: string; mfa: string | Uint8Array; }
export interface PendingItem { id: string; kind: "ip" | "trust"; nodeId: string; prefix?: string; fingerprint?: string; reasons: string[]; firstSeen: Date; }
export interface IssuedKey { keyId: string; privateKeyOnce: Uint8Array; validUntil: Date; }
export interface FallbackConfig { enabled: boolean; kind: "openai-compatible"; baseUrl: string; apiKeyEnv: string; modelMap?: Record<string, string>; }

export declare class BridgeAdmin {
  static open(session: OperatorSession): Promise<BridgeAdmin>;
  approvals: { list(): Promise<PendingItem[]>; approve(id: string, opts?: { prefixLen?: number }): Promise<void>; deny(id: string): Promise<void>; };
  trust: { accept(id: string, opts: { typedFingerprint: string }): Promise<void>; reject(id: string): Promise<void>; };
  keys: { list(): Promise<Array<{ keyId: string; nodeId: string; scopes: string[]; validUntil: Date; revoked: boolean }>>;
          issue(req: { nodeId: string; scopes: Array<"connect" | "publish" | "subscribe" | "admin">; validDays: number }): Promise<IssuedKey>;
          revoke(keyId: string): Promise<void>; };
  nodes: { revoke(nodeId: string): Promise<void>; };
  endpoints: { list(): Promise<Array<{ alias: string; label: string; kind: string; online: boolean }>>; };
  sessions: { list(): Promise<Array<{ alias: string; channelName: string; endpoint: string; openedAt: Date }>>; close(alias: string): Promise<void>; };
  fallback: { set(endpoint: string, cfg: FallbackConfig): Promise<void>; };
  audit: { query(q: { since?: Date; events?: string[] }): AsyncIterable<Record<string, unknown>>; };
  on(event: "approvalPending" | "trustWarning" | "endpointOffline", handler: (id: string) => void): void;
}
