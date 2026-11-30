namespace McpBridge.Domain.Operations.Audit;

// TODO(C-4): expose Signature as ReadOnlyMemory<byte> over a copy (CA1819).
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
