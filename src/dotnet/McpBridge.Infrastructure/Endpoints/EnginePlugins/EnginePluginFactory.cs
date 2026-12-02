using McpBridge.Application.Endpoints.EnginePlugins.Ports;
using McpBridge.Domain.Endpoints.EngineConnections;
using McpBridge.Domain.Endpoints.EnginePlugins;
using McpBridge.SharedKernel.Results;

namespace McpBridge.Infrastructure.Endpoints.EnginePlugins;

/// <summary>
/// Resolves connection to plugin spec to driver (ADR 0018). Drivers are registered here in code; a spec
/// can only select one by id, so configuration never loads code.
/// </summary>
public sealed class EnginePluginFactory(IReadOnlyDictionary<string, EnginePluginSpec> specs, Action<string>? warn = null) : IEnginePluginFactory
{
    // TODO(C-3): use FrozenDictionary for the driver table.
    private static readonly Dictionary<string, Func<EnginePluginSpec, EngineConnection, Action<string>?, IEnginePlugin>> Drivers = new(StringComparer.Ordinal)
    {
        [OpenAiCompatibleEnginePlugin.DriverId] = (spec, connection, warn) => new OpenAiCompatibleEnginePlugin(spec, connection, warn),
        [JsonLinesEnginePlugin.DriverId] = (spec, connection, warn) => new JsonLinesEnginePlugin(spec, connection, warn),
    };

    /// <summary>Loads every *.json plugin spec in a folder. One bad or duplicate spec fails the whole load.</summary>
    public static Result<EnginePluginFactory> FromDirectory(string directory, Action<string>? warn = null)
    {
        if (!Directory.Exists(directory))
        {
            return ErrorInfo.Validation("engine.plugin", $"Plugin folder not found: {directory}");
        }

        var specs = new Dictionary<string, EnginePluginSpec>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(directory, "*.json").Order(StringComparer.Ordinal))
        {
            var spec = EngineJsonReader.ReadSpec(File.ReadAllText(file));
            if (spec.IsFailure)
            {
                return ErrorInfo.Validation(spec.Error!.Code, $"{Path.GetFileName(file)}: {spec.Error.Message}");
            }

            if (!specs.TryAdd(spec.Value.Id, spec.Value))
            {
                return ErrorInfo.Validation("engine.spec", $"Plugin id '{spec.Value.Id}' is defined twice.");
            }
        }

        return new EnginePluginFactory(specs, warn);
    }

    public Result<IEnginePlugin> Create(EngineConnection connection)
    {
        if (!specs.TryGetValue(connection.PluginId, out var spec))
        {
            return ErrorInfo.Validation("engine.plugin", $"No plugin spec with id '{connection.PluginId}'.");
        }

        if (!Drivers.TryGetValue(spec.Driver, out var driver))
        {
            return ErrorInfo.Validation("engine.driver", $"Plugin '{spec.Id}' asks for unknown driver '{spec.Driver}'.");
        }

        var check = spec.CheckConnection(connection);
        return check.IsSuccess ? Result.Success(driver(spec, connection, warn)) : Result.Failure<IEnginePlugin>(check.Error!);
    }
}
