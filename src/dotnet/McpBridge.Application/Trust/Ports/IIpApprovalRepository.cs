using McpBridge.Domain.Trust.IpApprovals;
using McpBridge.SharedKernel.Identity;

namespace McpBridge.Application.Trust.Ports;

public interface IIpApprovalRepository
{
    public Task<IpApproval?> FindAsync(ApprovalId id, CancellationToken cancellationToken);

    public Task<IpApproval?> FindCoveringAsync(NodeId node, System.Net.IPAddress address, CancellationToken cancellationToken);

    public Task<IReadOnlyList<IpApproval>> ListPendingAsync(CancellationToken cancellationToken);

    public Task<int> CountPendingAsync(IpPrefix? prefix, CancellationToken cancellationToken);

    public Task SaveAsync(IpApproval approval, CancellationToken cancellationToken);
}

public interface IIdGenerator
{
    public string NewId(string prefix);
}
