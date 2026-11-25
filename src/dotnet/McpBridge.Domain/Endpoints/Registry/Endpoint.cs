using McpBridge.SharedKernel.Primitives;

namespace McpBridge.Domain.Endpoints.Registry;

public readonly record struct EndpointId(string Value)
{
    public override string ToString() => Value;
}

public readonly record struct EndpointAlias(string Value)
{
    public override string ToString() => Value;
}

public enum EndpointKind { McpProxy, Ollama, OpenAi, HfTgi }

/// <summary>An endpoint registered by an LMCPC (spec 005). Reverse requests are denied unless allowlisted.</summary>
public sealed class Endpoint : AggregateRoot<EndpointId>
{
    private readonly HashSet<string> _allowedClients;
    private readonly HashSet<string> _allowedReverseMethods;

    public Endpoint(EndpointId id, string displayLabel, EndpointKind kind, IEnumerable<string> allowedClients, IEnumerable<string>? allowedReverseMethods = null)
        : base(id)
    {
        DisplayLabel = displayLabel;
        Kind = kind;
        _allowedClients = new HashSet<string>(allowedClients, StringComparer.Ordinal);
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
