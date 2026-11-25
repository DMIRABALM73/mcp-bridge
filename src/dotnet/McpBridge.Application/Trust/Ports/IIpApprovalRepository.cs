using McpBridge.Domain.Trust.IpApprovals;
using McpBridge.SharedKernel.Identity;

namespace McpBridge.Application.Trust.Ports;

public interface IIpApprovalRepository
{
    Task<IpApproval?> FindAsync(ApprovalId id, CancellationToken cancellationToken);

    Task<IpApproval?> FindCoveringAsync(NodeId node, System.Net.IPAddress address, CancellationToken cancellationToken);

    Task<IReadOnlyList<IpApproval>> ListPendingAsync(CancellationToken cancellationToken);

    Task<int> CountPendingAsync(IpPrefix? prefix, CancellationToken cancellationToken);

    Task SaveAsync(IpApproval approval, CancellationToken cancellationToken);
}

public interface IIdGenerator
{
    string NewId(string prefix);
}
