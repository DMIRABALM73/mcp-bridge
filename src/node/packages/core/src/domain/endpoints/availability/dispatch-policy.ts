export type EndpointAvailability = "online" | "offline";
export type DispatchDecision = "runLocal" | "runCloud" | "failOffline";

export interface FallbackOption {
  enabled: boolean;
  kind: "openai-compatible";
  baseUrl: string;
  apiKeyEnv: string;
  modelMap?: Record<string, string>;
}

/** Offline rule (David, 2026-11-25), spec 008. Mirrors C# DispatchPolicy. */
export class DispatchPolicy {
  constructor(readonly fallback?: FallbackOption) {}

  decide(availability: EndpointAvailability, localOnly: boolean): DispatchDecision {
    if (availability === "online") return "runLocal";
    return !localOnly && this.fallback?.enabled ? "runCloud" : "failOffline";
  }

  onInterrupted(localOnly: boolean, attempts: number): DispatchDecision {
    return !localOnly && this.fallback?.enabled && attempts < 2 ? "runCloud" : "failOffline";
  }
}
