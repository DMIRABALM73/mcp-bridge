using McpBridge.Application.Abstractions;
using McpBridge.Application.Operations.Ports;
using McpBridge.Application.Trust.Ports;
using McpBridge.Domain.Trust.IpApprovals;
using McpBridge.SharedKernel.Results;
using McpBridge.SharedKernel.Time;

namespace McpBridge.Application.Trust.IpApprovals.ApprovePrefix;

/// <summary>FR-002-05, FR-002-06, FR-002-09.</summary>
public sealed class ApprovePrefixHandler(IIpApprovalRepository approvals, IAuditLog audit, IClock clock, TimeSpan approvalTtl)
    : ICommandHandler<ApprovePrefixCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(ApprovePrefixCommand command, CancellationToken cancellationToken)
    {
        var approval = await approvals.FindAsync(new ApprovalId(command.ItemId), cancellationToken);
        if (approval is null)
        {
            return ErrorInfo.Validation("approval.not_found", $"No pending item {command.ItemId}.");
        }

        IpPrefix? widened = null;
        if (command.PrefixLength is int length)
        {
            var network = new System.Net.IPAddress(approval.Prefix.Network.Span);
            var parsed = IpPrefix.FromAddress(network, length);
            if (parsed.IsFailure)
            {
                return parsed.Error!;
            }
            widened = parsed.Value;
        }

        var result = approval.Approve(command.OperatorId, clock.UtcNow, approvalTtl, widened);
        if (result.IsFailure)
        {
            return result.Error!;
        }

        await approvals.SaveAsync(approval, cancellationToken);
        await audit.RecordAsync(command.OperatorId, "approve_ip", $"{approval.Node}@{approval.Prefix}", command.From, $"expires {approval.ExpiresAt:O}", cancellationToken);
        return Unit.Value;
    }
}
