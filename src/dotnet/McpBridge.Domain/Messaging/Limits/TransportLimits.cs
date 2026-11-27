namespace McpBridge.Domain.Messaging.Limits;

/// <summary>Configurable transport limits with protocol defaults; effective value = min of both sides (FR-003-10).</summary>
public sealed record TransportLimits
{
    public uint MaxFrameBytes { get; init; } = 1 << 20;
    public uint MaxChunkBytes { get; init; } = 256 * 1024;
    public ulong MaxMessageBytes { get; init; } = 64UL << 20;
    public uint MaxStreams { get; init; } = 256;
    public uint InitialWindowBytes { get; init; } = 4 << 20;
    public uint ReassemblyTimeoutMs { get; init; } = 30_000;
    public uint HeartbeatIntervalMs { get; init; } = 15_000;
    public uint CompressMinBytes { get; init; } = 1024;
    public uint MaxMessagesPerSecond { get; init; } = 500;
    public uint WhitelistTtlSeconds { get; init; } = 300;
    public uint ApprovalTtlDays { get; init; } = 30;
    public uint MaxDecompressRatio { get; init; } = 100;
    public ulong RekeyAfterMessages { get; init; } = 1UL << 20;
    public uint ResumeWindowSeconds { get; init; } = 300;
    public uint MaxPendingPerPrefix { get; init; } = 4;
    public uint MaxPendingTotal { get; init; } = 256;

    public static TransportLimits Default { get; } = new();

    public TransportLimits Negotiate(TransportLimits other) => new()
    {
        MaxFrameBytes = Math.Min(MaxFrameBytes, other.MaxFrameBytes),
        MaxChunkBytes = Math.Min(MaxChunkBytes, other.MaxChunkBytes),
        MaxMessageBytes = Math.Min(MaxMessageBytes, other.MaxMessageBytes),
        MaxStreams = Math.Min(MaxStreams, other.MaxStreams),
        InitialWindowBytes = Math.Min(InitialWindowBytes, other.InitialWindowBytes),
        ReassemblyTimeoutMs = Math.Min(ReassemblyTimeoutMs, other.ReassemblyTimeoutMs),
        HeartbeatIntervalMs = Math.Min(HeartbeatIntervalMs, other.HeartbeatIntervalMs),
        CompressMinBytes = Math.Min(CompressMinBytes, other.CompressMinBytes),
        MaxMessagesPerSecond = Math.Min(MaxMessagesPerSecond, other.MaxMessagesPerSecond),
        WhitelistTtlSeconds = Math.Min(WhitelistTtlSeconds, other.WhitelistTtlSeconds),
        ApprovalTtlDays = Math.Min(ApprovalTtlDays, other.ApprovalTtlDays),
        MaxDecompressRatio = Math.Min(MaxDecompressRatio, other.MaxDecompressRatio),
        RekeyAfterMessages = Math.Min(RekeyAfterMessages, other.RekeyAfterMessages),
        ResumeWindowSeconds = Math.Min(ResumeWindowSeconds, other.ResumeWindowSeconds),
        MaxPendingPerPrefix = Math.Min(MaxPendingPerPrefix, other.MaxPendingPerPrefix),
        MaxPendingTotal = Math.Min(MaxPendingTotal, other.MaxPendingTotal),
    };

    /// <summary>Range checks from the protocol's limits table. Returns the names of out-of-range fields.</summary>
    public IReadOnlyList<string> Validate()
    {
        var bad = new List<string>();
        void Check(string name, ulong value, ulong min, ulong max)
        {
            if (value < min || value > max)
            {
                bad.Add(name);
            }
        }
        Check(nameof(MaxFrameBytes), MaxFrameBytes, 16 * 1024, 16 << 20);
        Check(nameof(MaxChunkBytes), MaxChunkBytes, 4 * 1024, MaxFrameBytes);
        Check(nameof(MaxMessageBytes), MaxMessageBytes, 1, 4UL << 30);
        Check(nameof(MaxStreams), MaxStreams, 1, 65_535);
        Check(nameof(InitialWindowBytes), InitialWindowBytes, 64 * 1024, 64 << 20);
        Check(nameof(ReassemblyTimeoutMs), ReassemblyTimeoutMs, 1_000, 600_000);
        Check(nameof(HeartbeatIntervalMs), HeartbeatIntervalMs, 1_000, 120_000);
        Check(nameof(CompressMinBytes), CompressMinBytes, 0, MaxChunkBytes);
        Check(nameof(MaxMessagesPerSecond), MaxMessagesPerSecond, 1, 100_000);
        Check(nameof(WhitelistTtlSeconds), WhitelistTtlSeconds, 30, 86_400);
        Check(nameof(ApprovalTtlDays), ApprovalTtlDays, 1, 365);
        Check(nameof(MaxDecompressRatio), MaxDecompressRatio, 2, 1_000);
        Check(nameof(RekeyAfterMessages), RekeyAfterMessages, 1_024, 1UL << 32);
        Check(nameof(ResumeWindowSeconds), ResumeWindowSeconds, 0, 3_600);
        Check(nameof(MaxPendingPerPrefix), MaxPendingPerPrefix, 1, 1_024);
        Check(nameof(MaxPendingTotal), MaxPendingTotal, 1, 1_024);
        return bad;
    }
}
