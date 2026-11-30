// TODO(C-2): replace IClock and SystemClock with TimeProvider.
// TODO(L-13): one top-level type per file (decision D-2).
namespace McpBridge.SharedKernel.Time;

/// <summary>The only way domain and application code learns the time.</summary>
public interface IClock
{
    public DateTimeOffset UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
