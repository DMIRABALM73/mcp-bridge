using System.Text.Json;
using System.Text.Json.Nodes;
using McpBridge.Domain.Endpoints.EngineConnections;
using McpBridge.SharedKernel.Results;

namespace McpBridge.Application.Endpoints.EnginePlugins.Ports;

/// <summary>
/// The contract between the engine adapter and one compatible client (ADR 0018). An instance is bound to
/// one connection. Tool names, arguments and results are neutral; the plugin translates them.
/// </summary>
public interface IEnginePlugin
{
    public EngineConnection Connection { get; }

    public EngineStreamFraming StreamFraming { get; }

    public bool SupportsAbort { get; }

    public Result<EnginePlan> CreatePlan(string toolName, JsonElement arguments, bool stream);

    /// <summary>Reads a complete (not streamed) engine reply. Streamed chunks are task T008-004.</summary>
    public Result<JsonObject> ReadReply(EngineTool tool, JsonElement body);
}

/// <summary>Resolves a connection to its plugin spec and driver.</summary>
public interface IEnginePluginFactory
{
    public Result<IEnginePlugin> Create(EngineConnection connection);
}
