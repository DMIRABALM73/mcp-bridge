// TODO(L-13): one top-level type per file (decision D-2).
namespace McpBridge.Domain.Endpoints.EngineConnections;

public enum EngineTool { Chat, Generate, Embed, ListModels }

/// <summary>The only four tools an engine connection can expose (spec 008, FR-008-01). Anything else is not a tool.</summary>
public static class EngineToolNames
{
    // TODO(C-3): use FrozenDictionary for this fixed lookup.
    private static readonly Dictionary<string, EngineTool> ByName = new(StringComparer.Ordinal)
    {
        ["chat"] = EngineTool.Chat,
        ["generate"] = EngineTool.Generate,
        ["embed"] = EngineTool.Embed,
        ["list_models"] = EngineTool.ListModels,
    };

    public static bool TryParse(string name, out EngineTool tool) => ByName.TryGetValue(name, out tool);

    public static string NameOf(EngineTool tool) => ByName.First(pair => pair.Value == tool).Key;
}

public sealed record EngineLimits(int MaxConcurrent, int MaxQueue, int MaxRequestSeconds, int? MaxContextTokens = null, int? MaxOutputTokens = null);

/// <summary>One engine instance, bound to exactly one plugin spec (ADR 0018).</summary>
public sealed record EngineConnection(
    string Id,
    string PluginId,
    Uri EngineUrl,
    IReadOnlyList<string> Models,
    IReadOnlySet<EngineTool> Tools,
    EngineLimits Limits,
    IReadOnlyDictionary<string, object> ParameterDefaults,
    bool AllowNonPrivateAddresses = false,
    bool Development = false)
{
    /// <summary>What an operator should be told when the adapter starts (ADR 0017).</summary>
    public IReadOnlyList<string> StartWarnings()
    {
        var warnings = new List<string>();
        if (AllowNonPrivateAddresses)
        {
            warnings.Add($"Connection '{Id}' may reach addresses outside loopback and private networks (allowNonPrivateAddresses).");
        }

        if (Development && EngineUrl.Scheme == Uri.UriSchemeHttp && !EngineUrl.IsLoopback)
        {
            warnings.Add($"Connection '{Id}' runs in a development environment: plain http is not limited to the local network.");
        }

        if (EngineUrl.Scheme == Uri.UriSchemeHttp && !EngineUrl.IsLoopback)
        {
            warnings.Add($"Connection '{Id}' uses plain http beyond loopback: prompts and answers cross the network unencrypted.");
        }

        return warnings;
    }
}
