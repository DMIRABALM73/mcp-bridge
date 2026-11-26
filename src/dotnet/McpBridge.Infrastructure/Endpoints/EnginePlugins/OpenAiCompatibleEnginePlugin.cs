using McpBridge.Application.Endpoints.EnginePlugins.Ports;
using McpBridge.Domain.Endpoints.EngineConnections;
using McpBridge.Domain.Endpoints.EnginePlugins;

namespace McpBridge.Infrastructure.Endpoints.EnginePlugins;

/// <summary>Driver for engines with an OpenAI-compatible API, which stream server-sent events (spec 010).</summary>
public sealed class OpenAiCompatibleEnginePlugin(EnginePluginSpec spec, EngineConnection connection, Action<string>? warn = null)
    : JsonHttpEnginePlugin(spec, connection, warn)
{
    public const string DriverId = "openai-compatible";

    public override EngineStreamFraming StreamFraming => EngineStreamFraming.ServerSentEvents;
}
