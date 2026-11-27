using System.Text.Json;
using System.Text.Json.Nodes;
using McpBridge.Domain.Endpoints.EngineConnections;
using McpBridge.SharedKernel.Results;

namespace McpBridge.Application.Endpoints.EnginePlugins.Ports;

/// <summary>How an engine frames a streamed reply.</summary>
public enum EngineStreamFraming { ServerSentEvents, JsonLines }

/// <summary>A request to send to the engine. <see cref="RelativePath"/> is relative to the connection's engine URL.</summary>
public sealed record EngineRequest(string Method, string RelativePath, JsonObject? Body);

/// <summary>Either a request for the engine, or a result the adapter can give without calling it.</summary>
public sealed record EnginePlan(EngineRequest? Request, JsonObject? LocalResult);

/// <summary>
/// The contract between the engine adapter and one compatible client (ADR 0018). An instance is bound to
/// one connection. Tool names, arguments and results are neutral; the plugin translates them.
/// </summary>
public interface IEnginePlugin
{
    EngineConnection Connection { get; }

    EngineStreamFraming StreamFraming { get; }

    bool SupportsAbort { get; }

    Result<EnginePlan> CreatePlan(string toolName, JsonElement arguments, bool stream);

    /// <summary>Reads a complete (not streamed) engine reply. Streamed chunks are task T008-004.</summary>
    Result<JsonObject> ReadReply(EngineTool tool, JsonElement body);
}

/// <summary>Resolves a connection to its plugin spec and driver.</summary>
public interface IEnginePluginFactory
{
    Result<IEnginePlugin> Create(EngineConnection connection);
}
