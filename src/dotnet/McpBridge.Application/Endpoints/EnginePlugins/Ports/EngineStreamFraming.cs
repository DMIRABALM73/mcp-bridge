using System.Text.Json.Nodes;

namespace McpBridge.Application.Endpoints.EnginePlugins.Ports;

/// <summary>How an engine frames a streamed reply.</summary>
public enum EngineStreamFraming { ServerSentEvents, JsonLines }

/// <summary>A request to send to the engine. <see cref="RelativePath"/> is relative to the connection's engine URL.</summary>
public sealed record EngineRequest(string Method, string RelativePath, JsonObject? Body);

/// <summary>Either a request for the engine, or a result the adapter can give without calling it.</summary>
public sealed record EnginePlan(EngineRequest? Request, JsonObject? LocalResult);
