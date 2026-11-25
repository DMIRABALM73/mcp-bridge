// BridgeAdmin TypeScript command API (spec 006, US2; contract: specs/006-operator-plane/contracts/bridge-admin.d.ts).
// Every call goes to the Admin service with the operator's MFA assertion; no other way in.
export interface OperatorSession { operator: string; mfa: string | Uint8Array }
export interface PendingItem { id: string; kind: "ip" | "trust"; nodeId: string; prefix?: string; fingerprint?: string; reasons: string[]; firstSeen: Date }
export interface IssuedKey { keyId: string; privateKeyOnce: Uint8Array; validUntil: Date }
export interface FallbackConfig { enabled: boolean; kind: "openai-compatible"; baseUrl: string; apiKeyEnv: string; modelMap?: Record<string, string> }
type AdminEvent = "approvalPending" | "trustWarning" | "endpointOffline";

const todo = (name: string): never => {
  throw new Error(`BridgeAdmin.${name}: not implemented (specs/006-operator-plane/tasks.md)`);
};

export class BridgeAdmin {
  private readonly handlers = new Map<AdminEvent, Array<(id: string) => void>>();

  private constructor(readonly session: OperatorSession) {}

  static async open(session: OperatorSession): Promise<BridgeAdmin> {
    if (!session.operator || !session.mfa) throw new Error("UNAUTHENTICATED: operator and MFA assertion are required");
    return new BridgeAdmin(session);
  }

  readonly approvals = {
    list: async (): Promise<PendingItem[]> => todo("approvals.list"),
    approve: async (_id: string, _opts?: { prefixLen?: number }): Promise<void> => todo("approvals.approve"),
    deny: async (_id: string): Promise<void> => todo("approvals.deny"),
  };

  readonly trust = {
    accept: async (_id: string, _opts: { typedFingerprint: string }): Promise<void> => todo("trust.accept"),
    reject: async (_id: string): Promise<void> => todo("trust.reject"),
  };

  readonly keys = {
    list: async (): Promise<Array<{ keyId: string; nodeId: string; scopes: string[]; validUntil: Date; revoked: boolean }>> => todo("keys.list"),
    issue: async (_req: { nodeId: string; scopes: Array<"connect" | "publish" | "subscribe" | "admin">; validDays: number }): Promise<IssuedKey> => todo("keys.issue"),
    revoke: async (_keyId: string): Promise<void> => todo("keys.revoke"),
  };

  readonly nodes = { revoke: async (_nodeId: string): Promise<void> => todo("nodes.revoke") };
  readonly endpoints = { list: async (): Promise<Array<{ alias: string; label: string; kind: string; online: boolean }>> => todo("endpoints.list") };
  readonly sessions = {
    list: async (): Promise<Array<{ alias: string; channelName: string; endpoint: string; openedAt: Date }>> => todo("sessions.list"),
    close: async (_alias: string): Promise<void> => todo("sessions.close"),
  };
  readonly fallback = { set: async (_endpoint: string, _cfg: FallbackConfig): Promise<void> => todo("fallback.set") };
  readonly audit = { query: (_q: { since?: Date; events?: string[] }): AsyncIterable<Record<string, unknown>> => todo("audit.query") };

  on(event: AdminEvent, handler: (id: string) => void): void {
    this.handlers.set(event, [...(this.handlers.get(event) ?? []), handler]);
  }
}
