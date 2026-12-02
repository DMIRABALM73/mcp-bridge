using McpBridge.Domain.Operations.Operators;

namespace McpBridge.Domain.Tests.Operations.Operators;

// TODO(L-14): rename to AdminOperatorTests.
public class OperatorTests
{
    private static AdminOperator As(OperatorRole role) => new(new OperatorId("op_1"), "Dana", role, MfaMethod.Totp, new byte[32]);

    [Theory]
    [InlineData(OperatorRole.Auditor, AdminAction.ReadAudit, true)]
    [InlineData(OperatorRole.Auditor, AdminAction.DecideIpPrefix, false)]
    [InlineData(OperatorRole.Approver, AdminAction.DecideTrustWarning, true)]
    [InlineData(OperatorRole.Approver, AdminAction.IssueKey, false)]
    [InlineData(OperatorRole.Admin, AdminAction.SetFallback, true)]
    public void RoleTable(OperatorRole role, AdminAction action, bool allowed) => Assert.Equal(allowed, As(role).Can(action));
}
