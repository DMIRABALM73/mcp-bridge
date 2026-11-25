namespace McpBridge.Domain.Operations.Audit;

/// <summary>Append-only, signed record of a human decision (spec 006, FR-006-06).</summary>
public sealed record AuditEntry(
    string Id,
    DateTimeOffset At,
    string OperatorId,
    string Action,
    string Target,
    string From,
    string Detail,
    byte[] Signature,
    string PrevHash);
