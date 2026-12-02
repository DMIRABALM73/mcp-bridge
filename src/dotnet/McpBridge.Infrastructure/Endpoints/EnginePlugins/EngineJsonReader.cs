using System.Text.Json;
using System.Text.Json.Serialization;
using McpBridge.Domain.Endpoints.EngineConnections;
using McpBridge.Domain.Endpoints.EnginePlugins;
using McpBridge.SharedKernel.Results;

namespace McpBridge.Infrastructure.Endpoints.EnginePlugins;

// TODO(L-9): split the plugin spec reader from the connection reader.
/// <summary>Strict JSON readers for plugin specs and connections: unknown fields and duplicate keys are errors.</summary>
public static class EngineJsonReader
{
    // TODO(C-13): base these options on JsonSerializerOptions.Strict (.NET 10) and keep the camel case policy.
    private static readonly JsonSerializerOptions Strict = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    private sealed record OperationDto(string Path, Dictionary<string, string> Result);

    private sealed record ParameterDto(
        string Wire, string Type, string[] AppliesTo, double? Min = null, double? Max = null,
        JsonElement? Default = null, string[]? Allowed = null, bool CallerSettable = true);

    private sealed record SpecDto(
        string Id, string DisplayLabel, string Driver, bool SupportsAbort,
        Dictionary<string, OperationDto> Operations, Dictionary<string, ParameterDto>? Parameters = null)
    {
        [JsonPropertyName("$schema")]
        public string? Schema { get; init; }
    }

    private sealed record LimitsDto(int MaxConcurrent, int MaxQueue, int MaxRequestSeconds, int? MaxContextTokens = null, int? MaxOutputTokens = null);

    private sealed record ConnectionDto(
        string Id, string Plugin, string EngineUrl, string[] Models, string[] Tools, LimitsDto Limits,
        Dictionary<string, JsonElement>? ParameterDefaults = null, bool AllowNonPrivateAddresses = false);

    // TODO(C-27): long method; split operation and parameter mapping.
    public static Result<EnginePluginSpec> ReadSpec(string json)
    {
        var read = Deserialize<SpecDto>(json, "engine.spec");
        if (read.IsFailure)
        {
            return read.Error!;
        }

        var dto = read.Value;
        var operations = new Dictionary<EngineTool, EngineOperation>();
        foreach (var (name, operation) in dto.Operations)
        {
            if (!EngineToolNames.TryParse(name, out var tool))
            {
                return ErrorInfo.Validation("engine.spec", $"'{name}' is not an engine tool.");
            }

            operations[tool] = new EngineOperation(operation.Path, operation.Result);
        }

        var parameters = new Dictionary<string, EngineParameter>(StringComparer.Ordinal);
        foreach (var (name, parameter) in dto.Parameters ?? [])
        {
            EngineParameterType? type = parameter.Type switch
            {
                "integer" => EngineParameterType.WholeNumber,
                "number" => EngineParameterType.Number,
                "boolean" => EngineParameterType.Boolean,
                "string" => EngineParameterType.Text,
                _ => null,
            };
            var tools = ReadTools(parameter.AppliesTo);
            var fallback = parameter.Default is JsonElement element ? ToValue(element) : null;
            if (type is null || tools is null || (parameter.Default is not null && fallback is null))
            {
                return ErrorInfo.Validation("engine.spec", $"Parameter '{name}' has an unknown type, tool or default.");
            }

            parameters[name] = new EngineParameter(
                parameter.Wire, type.Value, tools, parameter.Min, parameter.Max, fallback, parameter.Allowed, parameter.CallerSettable);
        }

        var spec = new EnginePluginSpec(dto.Id, dto.DisplayLabel, dto.Driver, dto.SupportsAbort, operations, parameters);
        var validation = spec.Validate();
        return validation.IsSuccess ? spec : validation.Error!;
    }

    // TODO(C-23): document the json parameter (CS1573).
    /// <param name="development">From the process environment, never from the connection document.</param>
    public static Result<EngineConnection> ReadConnection(string json, bool development = false)
    {
        var read = Deserialize<ConnectionDto>(json, "engine.connection");
        if (read.IsFailure)
        {
            return read.Error!;
        }

        var dto = read.Value;
        var url = EngineAddressPolicy.ParseUrl(dto.EngineUrl, dto.AllowNonPrivateAddresses, development);
        if (url.IsFailure)
        {
            return url.Error!;
        }

        var tools = ReadTools(dto.Tools);
        var limits = dto.Limits;
        if (dto.Id.Length == 0 || tools is null || tools.Count == 0 || dto.Models.Length == 0 || dto.Models.Any(string.IsNullOrEmpty)
            || limits.MaxConcurrent < 1 || limits.MaxQueue < 0 || limits.MaxRequestSeconds < 1
            || limits.MaxContextTokens < 1 || limits.MaxOutputTokens < 1)
        {
            return ErrorInfo.Validation("engine.connection", "A connection needs an id, listed models, known tools and positive limits.");
        }

        var defaults = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var (name, element) in dto.ParameterDefaults ?? [])
        {
            if (ToValue(element) is not { } value)
            {
                return ErrorInfo.Validation("engine.connection", $"Tuned default '{name}' must be a number, boolean or string.");
            }

            defaults[name] = value;
        }

        return new EngineConnection(
            dto.Id, dto.Plugin, url.Value, dto.Models, tools,
            new EngineLimits(limits.MaxConcurrent, limits.MaxQueue, limits.MaxRequestSeconds, limits.MaxContextTokens, limits.MaxOutputTokens),
            defaults, dto.AllowNonPrivateAddresses, development);
    }

    /// <summary>A scalar JSON value as long, double, bool or string; null for anything else.</summary>
    internal static object? ToValue(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Number => element.TryGetInt64(out var whole) ? whole : element.GetDouble(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.String => element.GetString(),
        _ => null,
    };

    private static HashSet<EngineTool>? ReadTools(IEnumerable<string> names)
    {
        var tools = new HashSet<EngineTool>();
        foreach (var name in names)
        {
            if (!EngineToolNames.TryParse(name, out var tool))
            {
                return null;
            }

            tools.Add(tool);
        }

        return tools;
    }

    private static Result<T> Deserialize<T>(string json, string code)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(json, Strict) is { } value
                ? value
                : ErrorInfo.Validation(code, "The document is empty.");
        }
        catch (JsonException ex)
        {
            return ErrorInfo.Validation(code, ex.Message);
        }
    }
}
