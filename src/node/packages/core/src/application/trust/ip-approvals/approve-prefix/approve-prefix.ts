import { fail, ok, type Result } from "../../../../shared-kernel/result.js";
import { IpPrefix } from "../../../../domain/trust/ip-approvals/ip-prefix.js";
import type { AuditLog, Clock, IpApprovalRepository } from "../../ports.js";

export interface ApprovePrefixCommand {
  itemId: string;
  operator: string;
  from: string;
  /** Wider prefix for this node only (CGNAT), e.g. 56. */
  prefixLen?: number;
}

export interface ApprovePrefixPorts {
  approvals: IpApprovalRepository;
  audit: AuditLog;
  clock: Clock;
  approvalTtlMs: number;
}

/** FR-002-05, FR-002-06, FR-002-09. Mirrors C# ApprovePrefixHandler. */
export async function approvePrefix(cmd: ApprovePrefixCommand, ports: ApprovePrefixPorts): Promise<Result<void>> {
  const approval = await ports.approvals.find(cmd.itemId);
  if (!approval) return fail("approval.not_found", `No pending item ${cmd.itemId}.`);

  let widened: IpPrefix | undefined;
  if (cmd.prefixLen !== undefined) {
    const parsed = IpPrefix.parse(`${approval.prefix.toString().split("/")[0]}/${cmd.prefixLen}`);
    if (!parsed.ok) return parsed;
    widened = parsed.value;
  }

  const now = ports.clock.now();
  const result = approval.approve(cmd.operator, now, ports.approvalTtlMs, widened);
  if (!result.ok) return result;

  await ports.approvals.save(approval);
  await ports.audit.record({ operator: cmd.operator, action: "approve_ip", target: `${approval.node}@${approval.prefix}`, from: cmd.from, detail: `expires ${approval.expiresAt?.toISOString()}` });
  return ok(undefined);
}
