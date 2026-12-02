using System.Text.Json;
using System.Text.Json.Nodes;
using McpBridge.Application.Endpoints.EnginePlugins.Ports;
using McpBridge.Domain.Endpoints.EngineConnections;
using McpBridge.Domain.Endpoints.EnginePlugins;
using McpBridge.SharedKernel.Results;

namespace McpBridge.Infrastructure.Endpoints.EnginePlugins;

/// <summary>
/// Shared behaviour of drivers for JSON-over-HTTP engines. Request fields and reply paths come from the
/// plugin spec; a driver adds what its wire format needs.
/// </summary>
public abstract class JsonHttpEnginePlugin(EnginePluginSpec spec, EngineConnection connection, Action<string>? warn) : IEnginePlugin
{
    // TODO(C-3): use FrozenSet.
    private static readonly string[] Roles = ["system", "user", "assistant"];

    public EngineConnection Connection { get; } = connection;

    public abstract EngineStreamFraming StreamFraming { get; }

    public bool SupportsAbort => spec.SupportsAbort;

    // TODO(C-27): long method; split argument checks, options and body.
    public Result<EnginePlan> CreatePlan(string toolName, JsonElement arguments, bool stream)
    {
        if (!EngineToolNames.TryParse(toolName, out var tool) || !Connection.Tools.Contains(tool))
        {
            return ErrorInfo.Validation("engine.tool", $"Tool '{toolName}' is not enabled.");
        }

        var bodyField = tool switch
        {
            EngineTool.Chat => "messages",
            EngineTool.Generate => "prompt",
            EngineTool.Embed => "input",
            _ => null,
        };
        string[] accepted = bodyField is null ? [] : tool == EngineTool.Embed ? ["model", bodyField] : ["model", bodyField, "options"];
        if (arguments.ValueKind != JsonValueKind.Object || arguments.EnumerateObject().Any(p => !accepted.Contains(p.Name)))
        {
            return BadArguments("The call has arguments this tool does not accept.");
        }

        if (bodyField is null)
        {
            if (!spec.Operations.TryGetValue(tool, out var listing))
            {
                return new EnginePlan(null, ModelList(Connection.Models));
            }

            return new EnginePlan(new EngineRequest("GET", listing.Path, null), null);
        }

        if (!arguments.TryGetProperty("model", out var model) || model.ValueKind != JsonValueKind.String
            || !Connection.Models.Contains(model.GetString()!))
        {
            return ErrorInfo.Validation("engine.model", "The model is not listed for this connection.");
        }

        if (!arguments.TryGetProperty(bodyField, out var content) || !IsValidContent(tool, content))
        {
            return BadArguments($"'{bodyField}' is missing or has the wrong shape.");
        }

        var requested = new Dictionary<string, object>(StringComparer.Ordinal);
        if (arguments.TryGetProperty("options", out var options))
        {
            if (options.ValueKind != JsonValueKind.Object)
            {
                return BadArguments("'options' must be an object.");
            }

            foreach (var option in options.EnumerateObject())
            {
                if (EngineJsonReader.ToValue(option.Value) is not { } value || !requested.TryAdd(option.Name, value))
                {
                    return ErrorInfo.Validation("engine.parameter", $"Option '{option.Name}' must be a single scalar value.");
                }
            }
        }

        var fields = spec.ResolveParameters(tool, requested, Connection);
        if (fields.IsFailure)
        {
            // The limit message holds only the parameter name and two numbers, never message content (FR-008-06).
            // TODO(C-6): compare with an error code constant.
            if (fields.Error!.Code == "engine.limit")
            {
                warn?.Invoke($"Connection '{Connection.Id}' refused a call: {fields.Error.Message}");
            }

            return fields.Error;
        }

        // TODO(C-17): convert JsonElement to JsonNode without parsing its raw text again (also in Select).
        var body = new JsonObject
        {
            ["model"] = model.GetString(),
            [bodyField] = JsonNode.Parse(content.GetRawText()),
        };
        if (tool is EngineTool.Chat or EngineTool.Generate)
        {
            body["stream"] = stream;
        }

        foreach (var field in fields.Value)
        {
            Write(body, field);
        }

        return new EnginePlan(new EngineRequest("POST", spec.Operations[tool].Path, body), null);
    }

    // TODO(C-27): long method; split the mapping of one field.
    public Result<JsonObject> ReadReply(EngineTool tool, JsonElement body)
    {
        if (!spec.Operations.TryGetValue(tool, out var operation))
        {
            return BadReply();
        }

        var result = new JsonObject();
        foreach (var (name, path) in operation.Result)
        {
            var found = Select(body, path.Split('.'), 0);
            var isTokenCount = name is "inputTokens" or "outputTokens";
            if (found is null)
            {
                if (isTokenCount)
                {
                    continue;
                }

                return BadReply();
            }

            // TODO(C-10): use var (IDE0007).
            JsonNode? mapped = name switch
            {
                "message" => Message(found),
                "text" => found is JsonValue v && v.GetValueKind() == JsonValueKind.String ? found : null,
                "embeddings" => found is JsonArray vectors && vectors.All(IsVector) ? found : null,
                "models" => found is JsonArray names && names.All(IsText)
                    ? ModelList(Connection.Models.Where(m => names.Any(n => n!.GetValue<string>() == m)))["models"]!.DeepClone()
                    : null,
                _ => found is JsonValue count && count.GetValueKind() == JsonValueKind.Number ? found : null,
            };
            if (mapped is null)
            {
                return BadReply();
            }

            result[name] = mapped;
        }

        return result;
    }

    private static bool IsValidContent(EngineTool tool, JsonElement content) => tool switch
    {
        EngineTool.Chat => content.ValueKind == JsonValueKind.Array && content.GetArrayLength() > 0 && content.EnumerateArray().All(IsMessage),
        EngineTool.Generate => content.ValueKind == JsonValueKind.String,
        _ => content.ValueKind == JsonValueKind.String
            || (content.ValueKind == JsonValueKind.Array && content.GetArrayLength() > 0 && content.EnumerateArray().All(i => i.ValueKind == JsonValueKind.String)),
    };

    // Text messages only: any other field would reach the engine unchecked, so it is refused.
    private static bool IsMessage(JsonElement message) =>
        message.ValueKind == JsonValueKind.Object
        && message.EnumerateObject().Count() == 2
        && message.TryGetProperty("role", out var role) && role.ValueKind == JsonValueKind.String && Roles.Contains(role.GetString())
        && message.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.String;

    private static void Write(JsonObject body, EngineFieldValue field)
    {
        var segments = field.Wire.Split('.');
        var target = body;
        foreach (var segment in segments[..^1])
        {
            if (target[segment] is not JsonObject child)
            {
                child = [];
                target[segment] = child;
            }

            target = child;
        }

        target[segments[^1]] = JsonSerializer.SerializeToNode(field.Value, field.Value.GetType());
    }

    /// <summary>Follows a dot path; a number indexes an array and '*' maps over every element.</summary>
    private static JsonNode? Select(JsonElement element, string[] path, int index)
    {
        if (index == path.Length)
        {
            return JsonNode.Parse(element.GetRawText());
        }

        var segment = path[index];
        if (segment == "*")
        {
            if (element.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var all = new JsonArray();
            foreach (var item in element.EnumerateArray())
            {
                if (Select(item, path, index + 1) is not { } selected)
                {
                    return null;
                }

                all.Add(selected);
            }

            return all;
        }

        if (element.ValueKind == JsonValueKind.Array)
        {
            return int.TryParse(segment, out var i) && i >= 0 && i < element.GetArrayLength() ? Select(element[i], path, index + 1) : null;
        }

        return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(segment, out var next)
            ? Select(next, path, index + 1)
            : null;
    }

    private static JsonObject? Message(JsonNode node) =>
        node is JsonObject message && IsText(message["role"]) && IsText(message["content"])
            ? new JsonObject { ["role"] = message["role"]!.DeepClone(), ["content"] = message["content"]!.DeepClone() }
            : null;

    private static bool IsText(JsonNode? node) => node is JsonValue v && v.GetValueKind() == JsonValueKind.String;

    private static bool IsVector(JsonNode? node) =>
        node is JsonArray vector && vector.All(n => n is JsonValue v && v.GetValueKind() == JsonValueKind.Number);

    private static JsonObject ModelList(IEnumerable<string> models) =>
        new() { ["models"] = new JsonArray([.. models.Select(m => (JsonNode)new JsonObject { ["name"] = m })]) };

    private static ErrorInfo BadArguments(string message) => ErrorInfo.Validation("engine.arguments", message);

    private static ErrorInfo BadReply() => ErrorInfo.Validation("engine.reply", "The engine reply does not match the plugin spec.");
}
