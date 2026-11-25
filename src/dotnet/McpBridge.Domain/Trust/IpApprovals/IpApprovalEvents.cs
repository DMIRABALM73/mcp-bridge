using McpBridge.SharedKernel.Identity;
using McpBridge.SharedKernel.Primitives;

namespace McpBridge.Domain.Trust.IpApprovals;

public sealed record IpApprovalRequested(ApprovalId Id, NodeId Node, IpPrefix Prefix, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record IpPrefixApproved(ApprovalId Id, NodeId Node, IpPrefix Prefix, string OperatorId, DateTimeOffset ExpiresAt, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record IpPrefixDenied(ApprovalId Id, NodeId Node, IpPrefix Prefix, string OperatorId, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record IpApprovalExpired(ApprovalId Id, NodeId Node, IpPrefix Prefix, DateTimeOffset OccurredAt) : IDomainEvent;
