namespace McpBridge.SharedKernel.Primitives;

/// <summary>Base for entities: identity equality.</summary>
public abstract class Entity<TId> where TId : notnull
{
    // TODO(C-10): primary constructor candidate (IDE0290).
    protected Entity(TId id) => Id = id;

    public TId Id { get; }

    public override bool Equals(object? obj) =>
        obj is Entity<TId> other && other.GetType() == GetType() && EqualityComparer<TId>.Default.Equals(Id, other.Id);

    public override int GetHashCode() => EqualityComparer<TId>.Default.GetHashCode(Id);
}
