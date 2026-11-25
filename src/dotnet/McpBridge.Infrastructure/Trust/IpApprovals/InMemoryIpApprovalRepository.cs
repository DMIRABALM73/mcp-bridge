using System.Collections.Concurrent;
using System.Net;
using McpBridge.Application.Trust.Ports;
using McpBridge.Domain.Trust.IpApprovals;
using McpBridge.SharedKernel.Identity;

namespace McpBridge.Infrastructure.Trust.IpApprovals;

/// <summary>Development and test implementation. Production uses the SQLite repository (task T002-009).</summary>
public sealed class InMemoryIpApprovalRepository : IIpApprovalRepository
{
    private readonly ConcurrentDictionary<ApprovalId, IpApproval> _items = new();

    public Task<IpApproval?> FindAsync(ApprovalId id, CancellationToken cancellationToken) =>
        Task.FromResult(_items.TryGetValue(id, out var a) ? a : null);

    public Task<IpApproval?> FindCoveringAsync(NodeId node, IPAddress address, CancellationToken cancellationToken) =>
        Task.FromResult(_items.Values.FirstOrDefault(a => a.Covers(node, address)));

    public Task<IReadOnlyList<IpApproval>> ListPendingAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<IpApproval>>(_items.Values.Where(a => a.Status == ApprovalStatus.Pending).OrderBy(a => a.RequestedAt).ToList());

    public Task<int> CountPendingAsync(IpPrefix? prefix, CancellationToken cancellationToken) =>
        Task.FromResult(_items.Values.Count(a => a.Status == ApprovalStatus.Pending && (prefix is null || a.Prefix == prefix)));

    public Task SaveAsync(IpApproval approval, CancellationToken cancellationToken)
    {
        _items[approval.Id] = approval;
        approval.ClearDomainEvents();
        return Task.CompletedTask;
    }
}
