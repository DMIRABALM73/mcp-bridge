namespace McpBridge.Domain.Trust.IpApprovals;

public enum GateDecision { Admit, RefusePrefixFull, RefuseTotalFull }

/// <summary>Limits connections waiting for approval: 4 per prefix and 256 total by default (FR-002-04).</summary>
public sealed class PendingGate(int maxPerPrefix = 4, int maxTotal = 256)
{
    public int MaxPerPrefix { get; } = maxPerPrefix;

    public int MaxTotal { get; } = maxTotal;

    public GateDecision Check(int pendingForPrefix, int pendingTotal) =>
        pendingTotal >= MaxTotal ? GateDecision.RefuseTotalFull
        : pendingForPrefix >= MaxPerPrefix ? GateDecision.RefusePrefixFull
        : GateDecision.Admit;
}
