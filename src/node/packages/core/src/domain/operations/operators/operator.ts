export type OperatorRole = "auditor" | "approver" | "admin";

export type AdminAction =
  | "readLogs" | "readAudit" | "readSessions"
  | "decideIpPrefix" | "decideTrustWarning"
  | "issueKey" | "revokeKey" | "revokeNode" | "registerEndpoint" | "changeConfig" | "addOperator" | "setFallback" | "closeSession";

const RANK: Record<OperatorRole, number> = { auditor: 1, approver: 2, admin: 3 };

/** Role table from spec 006. Roles are cumulative. */
export function can(role: OperatorRole, action: AdminAction): boolean {
  switch (action) {
    case "readLogs":
    case "readAudit":
    case "readSessions":
      return RANK[role] >= 1;
    case "decideIpPrefix":
    case "decideTrustWarning":
      return RANK[role] >= 2;
    default:
      return RANK[role] >= 3;
  }
}
