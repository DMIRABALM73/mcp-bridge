using McpBridge.SharedKernel.Primitives;

// TODO(L-13): one top-level type per file (decision D-2).
namespace McpBridge.Domain.Operations.Operators;

public readonly record struct OperatorId(string Value)
{
    public override string ToString() => Value;
}

public enum OperatorRole { Auditor = 1, Approver = 2, Admin = 3 }

public enum MfaMethod { WebAuthn, Totp }

public enum AdminAction
{
    ReadLogs, ReadAudit, ReadSessions,
    DecideIpPrefix, DecideTrustWarning,
    IssueKey, RevokeKey, RevokeNode, RegisterEndpoint, ChangeConfig, AddOperator, SetFallback, CloseSession,
}

/// <summary>An operator of the Admin interface (spec 006). Roles are cumulative.</summary>
public sealed class AdminOperator(OperatorId id, string displayName, OperatorRole role, MfaMethod mfa, byte[] signingPublicKey)
    : AggregateRoot<OperatorId>(id)
{
    public string DisplayName { get; } = displayName;

    public OperatorRole Role { get; } = role;

    public MfaMethod Mfa { get; } = mfa;

    // TODO(C-4): copy the key and expose ReadOnlyMemory<byte> (CA1819).
    public byte[] SigningPublicKey { get; } = signingPublicKey;

    public bool Can(AdminAction action) => action switch
    {
        AdminAction.ReadLogs or AdminAction.ReadAudit or AdminAction.ReadSessions => Role >= OperatorRole.Auditor,
        AdminAction.DecideIpPrefix or AdminAction.DecideTrustWarning => Role >= OperatorRole.Approver,
        _ => Role >= OperatorRole.Admin,
    };
}
