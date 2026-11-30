using System.Text.Json.Nodes;

// TODO(L-3): ports belong in Application/Endpoints/Ports/.
// TODO(L-4): three types in one file.
// TODO(L-13): one top-level type per file (decision D-2).
namespace McpBridge.Application.Endpoints.EnginePlugins.Ports;

/// <summary>How an engine frames a streamed reply.</summary>
public enum EngineStreamFraming { ServerSentEvents, JsonLines }

/// <summary>A request to send to the engine. <see cref="RelativePath"/> is relative to the connection's engine URL.</summary>
public sealed record EngineRequest(string Method, string RelativePath, JsonObject? Body);

/// <summary>Either a request for the engine, or a result the adapter can give without calling it.</summary>
public sealed record EnginePlan(EngineRequest? Request, JsonObject? LocalResult);
