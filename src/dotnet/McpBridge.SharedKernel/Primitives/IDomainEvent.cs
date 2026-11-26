namespace McpBridge.SharedKernel.Primitives;

/// <summary>Something that happened in a bounded context. Other contexts react to events, never to internals.</summary>
public interface IDomainEvent
{
    public DateTimeOffset OccurredAt { get; }
}
