# Data model: Operator plane and management surfaces

## Operator (aggregate root, Operations)

| Field | Rule |
|---|---|
| Id | `op_` + 26 base32 |
| Role | Auditor < Approver < Admin |
| Mfa | WebAuthn or Totp |
| SigningKey | Ed25519 public key |

`Can(action)` implements the role table: Auditor reads; Approver also decides IP prefixes and trust warnings; Admin also issues and revokes keys, registers endpoints, changes config, adds operators, sets fallback.

## AuditEntry (entity, Operations, append-only)

`At`, `OperatorId`, `Action` (ApproveIp, DenyIp, AcceptTrust, RejectTrust, IssueKey, RevokeKey, RevokeNode, CloseSession, SetFallback, ChangeConfig, AddOperator, Login), `Target`, `From`, `Detail`, `Signature`, `PrevHash`.
