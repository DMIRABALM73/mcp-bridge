namespace McpBridge.Domain.Endpoints.Availability;

public enum EndpointAvailability { Online, Offline }

public enum DispatchDecision { RunLocal, RunCloud, FailOffline }

public sealed record FallbackOption(bool Enabled, string Kind, string BaseUrl, string ApiKeyEnv, IReadOnlyDictionary<string, string> ModelMap);

/// <summary>
/// Offline rule (David, 2026-11-25): mark offline at once; switch new jobs to the cloud option when configured;
/// localOnly jobs never switch. An interrupted job is retried once on the cloud option (spec 008).
/// </summary>
public sealed class DispatchPolicy(FallbackOption? fallback)
{
    public FallbackOption? Fallback { get; } = fallback;

    public DispatchDecision Decide(EndpointAvailability availability, bool localOnly) =>
        availability == EndpointAvailability.Online ? DispatchDecision.RunLocal
        : !localOnly && Fallback is { Enabled: true } ? DispatchDecision.RunCloud
        : DispatchDecision.FailOffline;

    public DispatchDecision OnInterrupted(bool localOnly, int attempts) =>
        !localOnly && Fallback is { Enabled: true } && attempts < 2 ? DispatchDecision.RunCloud : DispatchDecision.FailOffline;
}
