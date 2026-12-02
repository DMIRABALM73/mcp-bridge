using McpBridge.SharedKernel.Identity;
using McpBridge.SharedKernel.Primitives;
using McpBridge.SharedKernel.Results;

// TODO(L-13): one top-level type per file (decision D-2).
namespace McpBridge.Domain.Trust.IpApprovals;

public readonly record struct ApprovalId(string Value)
{
    public override string ToString() => Value;
}

/// <summary>Operator approval of one (node id, prefix) pair (spec 002, FR-002-03..07).</summary>
public sealed class IpApproval : AggregateRoot<ApprovalId>
{
    private IpApproval(ApprovalId id, NodeId node, IpPrefix prefix, string? claimedAddress, string? reason, DateTimeOffset requestedAt)
        : base(id)
    {
        Node = node;
        Prefix = prefix;
        ClaimedAddress = claimedAddress;
        Reason = reason;
        RequestedAt = requestedAt;
        Status = ApprovalStatus.Pending;
    }

    public NodeId Node { get; }

    public IpPrefix Prefix { get; private set; }

    public ApprovalStatus Status { get; private set; }

    public string? ClaimedAddress { get; }

    public string? Reason { get; }

    public DateTimeOffset RequestedAt { get; }

    public DateTimeOffset? DecidedAt { get; private set; }

    public string? DecidedBy { get; private set; }

    public DateTimeOffset? ExpiresAt { get; private set; }

    public static IpApproval Request(ApprovalId id, NodeId node, IpPrefix prefix, DateTimeOffset now, string? claimedAddress = null, string? reason = null)
    {
        var approval = new IpApproval(id, node, prefix, claimedAddress, reason, now);
        approval.Raise(new IpApprovalRequested(id, node, prefix, now));
        return approval;
    }

    // TODO(L-12): use OperatorId from SharedKernel instead of string.
    /// <summary>Approve, optionally widening the prefix for this node only (CGNAT case).</summary>
    public Result Approve(string operatorId, DateTimeOffset now, TimeSpan ttl, IpPrefix? widened = null)
    {
        if (Status != ApprovalStatus.Pending)
        {
            return Result.Failure(ErrorInfo.Validation("approval.not_pending", $"Approval {Id} is {Status}."));
        }
        if (widened is not null)
        {
            if (widened.Family != Prefix.Family || widened.Length > Prefix.Length)
            {
                return Result.Failure(ErrorInfo.Validation("approval.bad_widen", "A widened prefix must be the same family and no longer than the requested one."));
            }
            Prefix = widened;
        }
        Status = ApprovalStatus.Approved;
        DecidedAt = now;
        DecidedBy = operatorId;
        ExpiresAt = now + ttl;
        Raise(new IpPrefixApproved(Id, Node, Prefix, operatorId, ExpiresAt.Value, now));
        return Result.Success();
    }

    public Result Deny(string operatorId, DateTimeOffset now)
    {
        if (Status != ApprovalStatus.Pending)
        {
            return Result.Failure(ErrorInfo.Validation("approval.not_pending", $"Approval {Id} is {Status}."));
        }
        Status = ApprovalStatus.Denied;
        DecidedAt = now;
        DecidedBy = operatorId;
        Raise(new IpPrefixDenied(Id, Node, Prefix, operatorId, now));
        return Result.Success();
    }

    public bool ExpireIfDue(DateTimeOffset now)
    {
        if (Status == ApprovalStatus.Approved && ExpiresAt <= now)
        {
            Status = ApprovalStatus.Expired;
            Raise(new IpApprovalExpired(Id, Node, Prefix, now));
            return true;
        }
        return false;
    }

    public bool Covers(NodeId node, System.Net.IPAddress address) =>
        Status == ApprovalStatus.Approved && node == Node && Prefix.Contains(address);
}
