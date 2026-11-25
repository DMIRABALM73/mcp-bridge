namespace McpBridge.Domain.Channel.Sessions;

/// <summary>Opaque alias the bridge issues in <c>SessionReady</c>; the only session id the bridge knows.</summary>
public readonly record struct SessionAlias(string Value)
{
    public override string ToString() => Value;
}
