using McpBridge.Application.Abstractions;
using McpBridge.Application.Trust.Ports;

// TODO(L-5): split query, handler and DTO.
// TODO(L-13): one top-level type per file (decision D-2).
namespace McpBridge.Application.Trust.IpApprovals.ListPending;

public sealed record PendingIpItem(string Id, string NodeId, string Prefix, string? ClaimedAddress, string? Reason, DateTimeOffset FirstSeen);

public sealed record ListPendingQuery : IQuery<IReadOnlyList<PendingIpItem>>;

public sealed class ListPendingHandler(IIpApprovalRepository approvals) : IQueryHandler<ListPendingQuery, IReadOnlyList<PendingIpItem>>
{
    public async Task<IReadOnlyList<PendingIpItem>> HandleAsync(ListPendingQuery query, CancellationToken cancellationToken)
    {
        var pending = await approvals.ListPendingAsync(cancellationToken);
        // TODO(C-10): use a collection expression (IDE0305).
        return pending
            .Select(a => new PendingIpItem(a.Id.Value, a.Node.Value, a.Prefix.ToString(), a.ClaimedAddress, a.Reason, a.RequestedAt))
            .ToList();
    }
}
