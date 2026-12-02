using System.Text.RegularExpressions;
using McpBridge.Domain.Endpoints.EngineConnections;
using McpBridge.SharedKernel.Results;

// TODO(L-13): one top-level type per file (decision D-2).
namespace McpBridge.Domain.Endpoints.EnginePlugins;

public enum EngineParameterType { WholeNumber, Number, Boolean, Text }

public sealed record EngineOperation(string Path, IReadOnlyDictionary<string, string> Result);

/// <summary>A tunable parameter: a neutral name mapped to an engine field, with its type and bounds.</summary>
public sealed record EngineParameter(
    string Wire,
    EngineParameterType Type,
    IReadOnlySet<EngineTool> AppliesTo,
    double? Min = null,
    double? Max = null,
    object? Default = null,
    IReadOnlyList<string>? Allowed = null,
    bool CallerSettable = true);

public sealed record EngineFieldValue(string Wire, object Value);

/// <summary>What one compatible client supports and how it is tuned (ADR 0018). Data only, never code.</summary>
public sealed partial record EnginePluginSpec(
    string Id,
    string DisplayLabel,
    string Driver,
    bool SupportsAbort,
    IReadOnlyDictionary<EngineTool, EngineOperation> Operations,
    IReadOnlyDictionary<string, EngineParameter> Parameters)
{
    public const string MaxContextTokens = "maxContextTokens";

    public const string MaxOutputTokens = "maxOutputTokens";

    private const int MaxTextLength = 256;

    // Fields the driver builds itself; a spec must not be able to overwrite them.
    // TODO(C-3): use FrozenSet for these fixed lookups.
    private static readonly string[] DriverFields = ["model", "messages", "prompt", "input", "stream"];

    private static readonly string[] UnsafeSegments = ["__proto__", "prototype", "constructor"];

    [GeneratedRegex(@"^[a-z0-9][a-z0-9.\-]{0,63}\z")]
    private static partial Regex IdPattern();

    [GeneratedRegex(@"^[a-z][A-Za-z0-9]{0,63}\z")]
    private static partial Regex ParameterNamePattern();

    [GeneratedRegex(@"^/(?!/)[A-Za-z0-9._~/\-]*\z")]
    private static partial Regex PathPattern();

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*\z")]
    private static partial Regex WirePattern();

    private static string RequiredResultField(EngineTool tool) => tool switch
    {
        EngineTool.Chat => "message",
        EngineTool.Generate => "text",
        EngineTool.Embed => "embeddings",
        _ => "models",
    };

    // TODO(C-27): long method; split operation and parameter checks.
    public Result Validate()
    {
        if (!IdPattern().IsMatch(Id) || DisplayLabel.Length == 0 || Operations.Count == 0)
        {
            return Invalid("A plugin spec needs a valid id, a display label and at least one operation.");
        }

        foreach (var (tool, operation) in Operations)
        {
            if (!PathPattern().IsMatch(operation.Path) || operation.Path.Split('/').Contains(".."))
            {
                return Invalid($"Operation path '{operation.Path}' must be a plain relative path.");
            }

            var required = RequiredResultField(tool);
            if (!operation.Result.ContainsKey(required)
                || operation.Result.Keys.Any(k => k != required && k is not ("inputTokens" or "outputTokens")))
            {
                return Invalid($"Operation '{EngineToolNames.NameOf(tool)}' must map '{required}', plus only inputTokens and outputTokens.");
            }
        }

        var wires = new List<string>();
        foreach (var (name, parameter) in Parameters)
        {
            var segments = parameter.Wire.Split('.');
            if (!ParameterNamePattern().IsMatch(name) || !WirePattern().IsMatch(parameter.Wire)
                || DriverFields.Contains(segments[0]) || segments.Any(s => UnsafeSegments.Contains(s)))
            {
                return Invalid($"Parameter '{name}' has an invalid name or target field.");
            }

            if (wires.Any(w => w == parameter.Wire || w.StartsWith(parameter.Wire + ".", StringComparison.Ordinal)
                || parameter.Wire.StartsWith(w + ".", StringComparison.Ordinal)))
            {
                return Invalid($"Parameter '{name}' writes the same target field as another parameter.");
            }

            wires.Add(parameter.Wire);

            if (parameter.AppliesTo.Count == 0
                || (name is MaxContextTokens or MaxOutputTokens && parameter.Type != EngineParameterType.WholeNumber))
            {
                return Invalid($"Parameter '{name}' needs a tool to apply to; token limits must be integers.");
            }

            if (parameter.Default is not null && Check(name, parameter, parameter.Default).IsFailure)
            {
                return Invalid($"The default of parameter '{name}' breaks its own rules.");
            }
        }

        return Result.Success();
    }

    /// <summary>Checks that a connection only asks for what this client supports and can enforce.</summary>
    public Result CheckConnection(EngineConnection connection)
    {
        // list_models can always be answered from the connection's own model list.
        if (connection.Tools.Any(t => t != EngineTool.ListModels && !Operations.ContainsKey(t)))
        {
            return Result.Failure(ErrorInfo.Validation("engine.connection", $"Plugin '{Id}' does not support every enabled tool."));
        }

        foreach (var (name, cap) in new[] { (MaxContextTokens, connection.Limits.MaxContextTokens), (MaxOutputTokens, connection.Limits.MaxOutputTokens) })
        {
            if (cap is not null && !Parameters.ContainsKey(name))
            {
                return Result.Failure(ErrorInfo.Validation("engine.connection", $"Plugin '{Id}' cannot enforce the {name} limit."));
            }
        }

        foreach (var (name, value) in connection.ParameterDefaults)
        {
            if (!Parameters.TryGetValue(name, out var parameter) || Check(name, parameter, value).IsFailure
                || ExceedsCap(name, value, connection.Limits))
            {
                return Result.Failure(ErrorInfo.Validation("engine.connection", $"Tuned default '{name}' is not valid for plugin '{Id}'."));
            }
        }

        return Result.Success();
    }

    // TODO(C-27): long method; split checking from merging.
    /// <summary>
    /// Turns a caller's neutral options into engine fields. A caller's value wins over the connection's
    /// tuned default, which wins over the spec default. An output cap is always sent, so output stays bounded.
    /// </summary>
    public Result<IReadOnlyList<EngineFieldValue>> ResolveParameters(
        EngineTool tool, IReadOnlyDictionary<string, object> requested, EngineConnection connection)
    {
        foreach (var (name, value) in requested)
        {
            if (!Parameters.TryGetValue(name, out var parameter) || !parameter.CallerSettable || !parameter.AppliesTo.Contains(tool))
            {
                return ErrorInfo.Validation("engine.parameter", $"Parameter '{name}' is not available here.");
            }

            var check = Check(name, parameter, value);
            if (check.IsFailure)
            {
                return check.Error!;
            }

            if (ExceedsCap(name, value, connection.Limits))
            {
                // TODO(C-6): make error codes constants.
                return ErrorInfo.Validation("engine.limit", $"{name} {AsNumber(value)} is above this connection's limit of {CapFor(name, connection.Limits)}.");
            }
        }

        var fields = new List<EngineFieldValue>();
        foreach (var (name, parameter) in Parameters.Where(p => p.Value.AppliesTo.Contains(tool)))
        {
            var cap = CapFor(name, connection.Limits);
            var value = requested.GetValueOrDefault(name) ?? connection.ParameterDefaults.GetValueOrDefault(name) ?? parameter.Default;
            if (value is not null && cap is int limit && ExceedsCap(name, value, connection.Limits))
            {
                value = (long)limit;
            }

            if (value is null && name == MaxOutputTokens && cap is int outputCap)
            {
                value = (long)outputCap;
            }

            if (value is not null)
            {
                fields.Add(new EngineFieldValue(parameter.Wire, value));
            }
        }

        return fields;
    }

    private static int? CapFor(string name, EngineLimits limits) => name switch
    {
        MaxContextTokens => limits.MaxContextTokens,
        MaxOutputTokens => limits.MaxOutputTokens,
        _ => null,
    };

    private static bool ExceedsCap(string name, object value, EngineLimits limits) =>
        CapFor(name, limits) is int cap && AsNumber(value) > cap;

    private static double? AsNumber(object value) => value switch
    {
        long l => l,
        int i => i,
        double d => d,
        _ => null,
    };

    private static Result Check(string name, EngineParameter parameter, object value)
    {
        var number = AsNumber(value);
        var typeMatches = parameter.Type switch
        {
            EngineParameterType.WholeNumber => number is double n && double.IsInteger(n),
            EngineParameterType.Number => number is double n && double.IsFinite(n),
            EngineParameterType.Boolean => value is bool,
            _ => value is string text && text.Length <= MaxTextLength && (parameter.Allowed?.Contains(text) ?? true),
        };

        return typeMatches && !(number < parameter.Min) && !(number > parameter.Max)
            ? Result.Success()
            : Result.Failure(ErrorInfo.Validation("engine.parameter", $"Parameter '{name}' has the wrong type or is out of bounds."));
    }

    private static Result Invalid(string message) => Result.Failure(ErrorInfo.Validation("engine.spec", message));
}
