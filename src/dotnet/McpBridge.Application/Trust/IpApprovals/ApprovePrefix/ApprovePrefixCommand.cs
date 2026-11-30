using McpBridge.Application.Abstractions;

namespace McpBridge.Application.Trust.IpApprovals.ApprovePrefix;

// TODO(C-23): document the From parameter (CS1573).
// TODO(L-12): use OperatorId from SharedKernel instead of string.
/// <param name="ItemId">Pending item id.</param>
/// <param name="OperatorId">Authenticated operator (role Approver or higher, checked by the Admin service).</param>
/// <param name="PrefixLength">Optional wider prefix for this node only (CGNAT), e.g. 56 for IPv6.</param>
public sealed record ApprovePrefixCommand(string ItemId, string OperatorId, string From, int? PrefixLength = null) : ICommand<Unit>;
