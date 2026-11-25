import { fail, ok, type Result } from "../../../shared-kernel/result.js";
import { IpPrefix } from "./ip-prefix.js";

export type ApprovalStatus = "pending" | "approved" | "denied" | "expired";

export type IpApprovalEvent =
  | { type: "IpApprovalRequested"; id: string; node: string; prefix: string; at: Date }
  | { type: "IpPrefixApproved"; id: string; node: string; prefix: string; operator: string; expiresAt: Date; at: Date }
  | { type: "IpPrefixDenied"; id: string; node: string; prefix: string; operator: string; at: Date }
  | { type: "IpApprovalExpired"; id: string; node: string; prefix: string; at: Date };

/** Operator approval of one (node id, prefix) pair. Mirrors C# McpBridge.Domain.Trust.IpApprovals.IpApproval. */
export class IpApproval {
  readonly events: IpApprovalEvent[] = [];
  status: ApprovalStatus = "pending";
  decidedBy?: string;
  decidedAt?: Date;
  expiresAt?: Date;

  private constructor(readonly id: string, readonly node: string, public prefix: IpPrefix, readonly requestedAt: Date) {}

  static request(id: string, node: string, prefix: IpPrefix, now: Date): IpApproval {
    const a = new IpApproval(id, node, prefix, now);
    a.events.push({ type: "IpApprovalRequested", id, node, prefix: prefix.toString(), at: now });
    return a;
  }

  approve(operator: string, now: Date, ttlMs: number, widened?: IpPrefix): Result<void> {
    if (this.status !== "pending") return fail("approval.not_pending", `Approval ${this.id} is ${this.status}.`);
    if (widened) {
      if (widened.family !== this.prefix.family || widened.length > this.prefix.length)
        return fail("approval.bad_widen", "A widened prefix must be the same family and no longer than the requested one.");
      this.prefix = widened;
    }
    this.status = "approved";
    this.decidedBy = operator;
    this.decidedAt = now;
    this.expiresAt = new Date(now.getTime() + ttlMs);
    this.events.push({ type: "IpPrefixApproved", id: this.id, node: this.node, prefix: this.prefix.toString(), operator, expiresAt: this.expiresAt, at: now });
    return ok(undefined);
  }

  deny(operator: string, now: Date): Result<void> {
    if (this.status !== "pending") return fail("approval.not_pending", `Approval ${this.id} is ${this.status}.`);
    this.status = "denied";
    this.decidedBy = operator;
    this.decidedAt = now;
    this.events.push({ type: "IpPrefixDenied", id: this.id, node: this.node, prefix: this.prefix.toString(), operator, at: now });
    return ok(undefined);
  }

  expireIfDue(now: Date): boolean {
    if (this.status === "approved" && this.expiresAt && this.expiresAt <= now) {
      this.status = "expired";
      this.events.push({ type: "IpApprovalExpired", id: this.id, node: this.node, prefix: this.prefix.toString(), at: now });
      return true;
    }
    return false;
  }

  covers(node: string, address: string): boolean {
    return this.status === "approved" && node === this.node && this.prefix.contains(address);
  }
}

export type GateDecision = "admit" | "refusePrefixFull" | "refuseTotalFull";

/** 4 pending per prefix, 256 total by default (FR-002-04). */
export const pendingGate = (pendingForPrefix: number, pendingTotal: number, maxPerPrefix = 4, maxTotal = 256): GateDecision =>
  pendingTotal >= maxTotal ? "refuseTotalFull" : pendingForPrefix >= maxPerPrefix ? "refusePrefixFull" : "admit";
