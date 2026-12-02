using McpBridge.SharedKernel.Primitives;

// TODO(L-13): one top-level type per file (decision D-2).
namespace McpBridge.Domain.Endpoints.Registry;

public readonly record struct EndpointId(string Value)
{
    public override string ToString() => Value;
}

public readonly record struct EndpointAlias(string Value)
{
    public override string ToString() => Value;
}

public enum EndpointKind { McpProxy, LlmEngine }

/// <summary>An endpoint registered by an LMCPC (spec 005). Reverse requests are denied unless allowlisted.</summary>
public sealed class Endpoint : AggregateRoot<EndpointId>
{
    private readonly HashSet<string> _allowedClients;
    private readonly HashSet<string> _allowedReverseMethods;

    // TODO(C-10): primary constructor candidate (IDE0290).
    public Endpoint(EndpointId id, string displayLabel, EndpointKind kind, IEnumerable<string> allowedClients, IEnumerable<string>? allowedReverseMethods = null)
        : base(id)
    {
        DisplayLabel = displayLabel;
        Kind = kind;
        _allowedClients = new HashSet<string>(allowedClients, StringComparer.Ordinal);
        // TODO(C-10): use an empty collection expression (IDE0301).
        _allowedReverseMethods = new HashSet<string>(allowedReverseMethods ?? Array.Empty<string>(), StringComparer.Ordinal);
    }

    public string DisplayLabel { get; }

    public EndpointKind Kind { get; }

    public EndpointAlias? Alias { get; private set; }

    public IReadOnlyCollection<string> AllowedClients => _allowedClients;

    public void AssignAlias(EndpointAlias alias) => Alias = alias;

    /// <summary>Empty allowed-clients means nobody (deny by default).</summary>
    public bool Allows(string client) => _allowedClients.Contains(client);

    public bool AllowsReverse(string method) => _allowedReverseMethods.Contains(method);
}
