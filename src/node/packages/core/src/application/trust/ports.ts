import type { IpApproval } from "../../domain/trust/ip-approvals/ip-approval.js";

export interface IpApprovalRepository {
  find(id: string): Promise<IpApproval | undefined>;
  listPending(): Promise<IpApproval[]>;
  save(approval: IpApproval): Promise<void>;
}

export interface AuditLog {
  record(entry: { operator: string; action: string; target: string; from: string; detail: string }): Promise<void>;
}

export interface Clock {
  now(): Date;
}
