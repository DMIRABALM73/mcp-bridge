// LC engine adapter: exposes a privately hosted LLM engine as MCP tools chat, generate, embed, list_models (spec 008).
// Subscribes to the LMCPC over LCP. One connection file selects one plugin spec (ADR 0018); the engine
// address is loopback or private network unless the connection opts in to more (ADR 0017).
using McpBridge.Infrastructure.Endpoints.EnginePlugins;

// TODO(L-10): move startup logic to Features/EngineAdapter/.
// TODO(C-18): log through ILogger with LoggerMessage source generation.
// TODO(C-20): read settings through validated options.
// TODO(C-26): replace the task ids in the console message.
var connectionFile = Environment.GetEnvironmentVariable("MCPBRIDGE_ENGINE_CONNECTION");
var pluginFolder = Environment.GetEnvironmentVariable("MCPBRIDGE_ENGINE_PLUGINS");
if (!File.Exists(connectionFile) || string.IsNullOrEmpty(pluginFolder))
{
    Console.Error.WriteLine("Set MCPBRIDGE_ENGINE_CONNECTION to a connection JSON file and MCPBRIDGE_ENGINE_PLUGINS to the plugin spec folder.");
    return 2;
}

// Only the exact environment name relaxes anything; unset or unknown counts as production.
var development = string.Equals(Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT"), "Development", StringComparison.OrdinalIgnoreCase);
var connection = EngineJsonReader.ReadConnection(File.ReadAllText(connectionFile), development);
var factory = EnginePluginFactory.FromDirectory(pluginFolder, message => Console.Error.WriteLine($"Warning: {message}"));
if (connection.IsFailure || factory.IsFailure)
{
    var error = connection.Error ?? factory.Error!;
    Console.Error.WriteLine($"{error.Code}: {error.Message}");
    return 2;
}

var plugin = factory.Value.Create(connection.Value);
if (plugin.IsFailure)
{
    Console.Error.WriteLine($"{plugin.Error!.Code}: {plugin.Error.Message}");
    return 2;
}

foreach (var warning in connection.Value.StartWarnings())
{
    Console.Error.WriteLine($"Warning: {warning}");
}

Console.Error.WriteLine($"Engine connection '{connection.Value.Id}' is valid, but serving calls is not implemented yet (tasks T008-003..T008-006).");
return 1;
