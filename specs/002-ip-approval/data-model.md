# Data model: IP whitelist with operator approval

## IpPrefix (value object, Trust)

| Field | Rule |
|---|---|
| Family | V4 or V6 |
| Network | 4 or 16 bytes, host bits zeroed |
| Length | V4 0-32, V6 0-128; default 32 / 64 |

`IpPrefix.FromAddress(bytes, length?)` normalises IPv4-mapped IPv6 to V4 and zeroes host bits. `Contains(address)` tests membership.

## IpApproval (aggregate root, Trust)

| Field | Type |
|---|---|
| Id | `ApprovalId` (`ap_` + 26 base32) |
| Node | `NodeId` |
| Prefix | `IpPrefix` |
| Status | Pending, Approved, Denied, Expired |
| RequestedAt, DecidedAt, ExpiresAt | instants |
| DecidedBy | `OperatorId?` |
| ClaimedAddress, Reason | shown to the operator |

Transitions: Pending -> Approved (`Approve(operator, now, ttl)`), Pending -> Denied (`Deny`), Approved -> Expired (`ExpireIfDue(now)`). Approve or Deny on a non-pending item returns an error result.

Events: `IpApprovalRequested`, `IpPrefixApproved`, `IpPrefixDenied`, `IpApprovalExpired`.

## PendingGate (domain service)

Enforces 4 per prefix and 256 total given current counts; returns Admit or Refuse.
