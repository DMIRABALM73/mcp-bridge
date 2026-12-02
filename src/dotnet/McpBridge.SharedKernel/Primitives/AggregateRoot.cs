namespace McpBridge.SharedKernel.Primitives;

/// <summary>Aggregate root: the only entry point to change an aggregate; collects domain events.</summary>
public abstract class AggregateRoot<TId> : Entity<TId> where TId : notnull
{
    private readonly List<IDomainEvent> _events = [];

    // TODO(C-10): primary constructor candidate (IDE0290).
    protected AggregateRoot(TId id) : base(id) { }

    public IReadOnlyList<IDomainEvent> DomainEvents => _events;

    protected void Raise(IDomainEvent domainEvent) => _events.Add(domainEvent);

    public void ClearDomainEvents() => _events.Clear();
}
