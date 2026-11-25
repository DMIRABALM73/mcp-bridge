using McpBridge.Domain.Messaging.Limits;

namespace McpBridge.Domain.Tests.Messaging.Limits;

public class TransportLimitsTests
{
    [Fact] public void Defaults_are_in_range() => Assert.Empty(TransportLimits.Default.Validate());

    [Fact]
    public void Negotiation_takes_the_minimum()
    {
        var site = TransportLimits.Default with { MaxChunkBytes = 65_536, MaxStreams = 16 };
        var effective = TransportLimits.Default.Negotiate(site);
        Assert.Equal(65_536u, effective.MaxChunkBytes);
        Assert.Equal(16u, effective.MaxStreams);
        Assert.Equal(TransportLimits.Default.MaxFrameBytes, effective.MaxFrameBytes);
    }

    [Fact] public void Out_of_range_is_reported() => Assert.Contains("HeartbeatIntervalMs", (TransportLimits.Default with { HeartbeatIntervalMs = 10 }).Validate());
}
