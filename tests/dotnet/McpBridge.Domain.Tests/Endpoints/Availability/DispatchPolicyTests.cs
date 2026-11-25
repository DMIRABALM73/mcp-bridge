using McpBridge.Domain.Endpoints.Availability;

namespace McpBridge.Domain.Tests.Endpoints.Availability;

public class DispatchPolicyTests
{
    private static readonly FallbackOption Cloud = new(true, "openai-compatible", "https://cloud.example/v1", "CLOUD_LLM_KEY", new Dictionary<string, string>());

    [Theory]
    [InlineData(EndpointAvailability.Online, false, true, DispatchDecision.RunLocal)]
    [InlineData(EndpointAvailability.Offline, false, true, DispatchDecision.RunCloud)]
    [InlineData(EndpointAvailability.Offline, true, true, DispatchDecision.FailOffline)]
    [InlineData(EndpointAvailability.Offline, false, false, DispatchDecision.FailOffline)]
    public void Offline_rule(EndpointAvailability availability, bool localOnly, bool fallbackConfigured, DispatchDecision expected)
    {
        var policy = new DispatchPolicy(fallbackConfigured ? Cloud : null);
        Assert.Equal(expected, policy.Decide(availability, localOnly));
    }

    [Fact]
    public void Interrupted_job_retries_once_on_cloud()
    {
        var policy = new DispatchPolicy(Cloud);
        Assert.Equal(DispatchDecision.RunCloud, policy.OnInterrupted(localOnly: false, attempts: 1));
        Assert.Equal(DispatchDecision.FailOffline, policy.OnInterrupted(localOnly: false, attempts: 2));
        Assert.Equal(DispatchDecision.FailOffline, policy.OnInterrupted(localOnly: true, attempts: 1));
    }
}
