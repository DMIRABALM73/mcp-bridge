using McpBridge.Application.Endpoints.EnginePlugins.Ports;
using McpBridge.Domain.Endpoints.EngineConnections;
using McpBridge.Domain.Endpoints.EnginePlugins;

namespace McpBridge.Infrastructure.Endpoints.EnginePlugins;

/// <summary>Driver for engines whose native API streams one JSON object per line (spec 008).</summary>
public sealed class JsonLinesEnginePlugin(EnginePluginSpec spec, EngineConnection connection, Action<string>? warn = null)
    : JsonHttpEnginePlugin(spec, connection, warn)
{
    public const string DriverId = "json-lines";

    public override EngineStreamFraming StreamFraming => EngineStreamFraming.JsonLines;
}
