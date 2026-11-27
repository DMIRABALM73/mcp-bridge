using System.Text.Json;
using System.Text.Json.Nodes;
using McpBridge.Infrastructure.Endpoints.EnginePlugins;

namespace McpBridge.Infrastructure.Tests.Endpoints.EnginePlugins;

/// <summary>ADR 0018: a spec is data, validated fail-closed, and the factory resolves only built-in drivers.</summary>
#pragma warning disable CA2026 // Preferir JsonElement.Parse en lugar de JsonDocument.Parse(). RootElement
public class EnginePluginSpecTests
{
    private const string Spec = """
        { "id": "test-client", "displayLabel": "Test", "driver": "json-lines", "supportsAbort": true,
          "operations": { "chat": { "path": "/api/chat", "result": { "message": "message" } } },
          "parameters": { "topK": { "wire": "options.top_k", "type": "integer", "min": 1, "appliesTo": ["chat"] } } }
        """;

    private const string Connection = """
        { "id": "c1", "plugin": "test-client", "engineUrl": "http://127.0.0.1:8000", "models": ["m"], "tools": ["chat"],
          "limits": { "maxConcurrent": 1, "maxQueue": 0, "maxRequestSeconds": 30 } }
        """;

    private static string Changed(string json, Action<JsonObject> change)
    {
        var document = (JsonObject)JsonNode.Parse(json)!;
        change(document);
        return document.ToJsonString();
    }

    private static EnginePluginFactory FactoryFor(string specJson)
    {
        var spec = EngineJsonReader.ReadSpec(specJson).Value;
        return new EnginePluginFactory(new Dictionary<string, McpBridge.Domain.Endpoints.EnginePlugins.EnginePluginSpec> { [spec.Id] = spec });
    }

    [Fact]
    public void AcceptsAValidSpec() => Assert.True(EngineJsonReader.ReadSpec(Spec).IsSuccess);

    [Fact]
    public void ANewParameterNeedsOnlyJson()
    {
        var json = """{ "model": "m", "messages": [{ "role": "user", "content": "x" }], "options": { "topK": 40 } }""";
        var plugin = FactoryFor(Spec).Create(EngineJsonReader.ReadConnection(Connection).Value).Value;
        var arguments = JsonDocument.Parse(json).RootElement;


        var plan = plugin.CreatePlan("chat", arguments, stream: false).Value;

        Assert.Equal(40, (int)plan.Request!.Body!["options"]!["top_k"]!);
    }

    [Theory]
    [InlineData("absolute path to another host", "operations.chat.path", "\"http://8.8.8.8/api/chat\"")]
    [InlineData("scheme-relative path", "operations.chat.path", "\"//other.host/api\"")]
    [InlineData("path traversal", "operations.chat.path", "\"/api/../admin\"")]
    [InlineData("path with a query", "operations.chat.path", "\"/api/chat?x=1\"")]
    [InlineData("overwrites a driver field", "parameters.topK.wire", "\"model\"")]
    [InlineData("writes under a driver field", "parameters.topK.wire", "\"messages.role\"")]
    [InlineData("prototype segment", "parameters.topK.wire", "\"options.__proto__\"")]
    [InlineData("unknown parameter type", "parameters.topK.type", "\"object\"")]
    [InlineData("default below the minimum", "parameters.topK.default", "0")]
    [InlineData("unknown field", "loadAssembly", "\"evil.dll\"")]
    [InlineData("unknown operation", "operations.pull", "{ \"path\": \"/api/pull\", \"result\": {} }")]
    [InlineData("missing required reply field", "operations.chat.result", "{}")]
    public void RefusesAnUnsafeOrInvalidSpec(string reason, string at, string value)
    {
        var path = at.Split('.');
        var changed = Changed(Spec, document =>
        {
            var target = path[..^1].Aggregate(document, (node, key) => (JsonObject)node[key]!);
            target[path[^1]] = JsonNode.Parse(value);
        });

        Assert.True(EngineJsonReader.ReadSpec(changed).IsFailure, reason);
    }

    [Fact]
    public void RefusesDuplicateKeys() =>
        Assert.True(EngineJsonReader.ReadSpec(Spec.Replace("\"id\": \"test-client\",", "\"id\": \"a\", \"id\": \"test-client\",")).IsFailure);

    [Fact]
    public void FactoryRefusesAnUnknownDriver()
    {
        var factory = FactoryFor(Changed(Spec, d => d["driver"] = "Some.Assembly.Type"));

        var created = factory.Create(EngineJsonReader.ReadConnection(Connection).Value);

        Assert.Equal("engine.driver", created.Error!.Code);
    }

    [Fact]
    public void FactoryRefusesAnUnknownPlugin()
    {
        var connection = EngineJsonReader.ReadConnection(Changed(Connection, d => d["plugin"] = "missing")).Value;

        Assert.Equal("engine.plugin", FactoryFor(Spec).Create(connection).Error!.Code);
    }

    [Theory]
    [InlineData("tools", "[\"embed\"]")]
    [InlineData("limits", "{ \"maxConcurrent\": 1, \"maxQueue\": 0, \"maxRequestSeconds\": 30, \"maxOutputTokens\": 10 }")]
    [InlineData("parameterDefaults", "{ \"unknown\": 1 }")]
    [InlineData("parameterDefaults", "{ \"topK\": 0 }")]
    public void FactoryRefusesAConnectionThePluginCannotHonour(string field, string value)
    {
        var connection = EngineJsonReader.ReadConnection(Changed(Connection, d => d[field] = JsonNode.Parse(value))).Value;

        Assert.Equal("engine.connection", FactoryFor(Spec).Create(connection).Error!.Code);
    }

    [Fact]
    public void FactoryAcceptsAValidTunedDefault()
    {
        var connection = EngineJsonReader.ReadConnection(Changed(Connection, d => d["parameterDefaults"] = JsonNode.Parse("{ \"topK\": 1 }"))).Value;

        Assert.True(FactoryFor(Spec).Create(connection).IsSuccess);
    }

    [Theory]
    [InlineData("\"topK\": 40", 100, 0)]
    [InlineData("\"maxOutputTokens\": 100", 100, 0)]
    [InlineData("\"maxOutputTokens\": 101", 100, 1)]
    [InlineData("\"topK\": 0", 100, 0)]
    public void WarnsOnlyWhenACallIsRefusedForExceedingALimit(string option, int limit, int expected)
    {
        var spec = Changed(Spec, d => d["parameters"]!["maxOutputTokens"] =
            JsonNode.Parse("""{ "wire": "options.limit", "type": "integer", "min": 1, "appliesTo": ["chat"] }"""));
        var connection = Changed(Connection, d => d["limits"]!["maxOutputTokens"] = limit);
        var read = EngineJsonReader.ReadSpec(spec).Value;
        var warnings = new List<string>();
        var factory = new EnginePluginFactory(
            new Dictionary<string, McpBridge.Domain.Endpoints.EnginePlugins.EnginePluginSpec> { [read.Id] = read }, warnings.Add);
        var plugin = factory.Create(EngineJsonReader.ReadConnection(connection).Value).Value;
        var arguments = JsonDocument.Parse(
            $$"""{ "model": "m", "messages": [{ "role": "user", "content": "private text" }], "options": { {{option}} } }""").RootElement;

        plugin.CreatePlan("chat", arguments, stream: false);

        Assert.Equal(expected, warnings.Count);
        Assert.All(warnings, warning =>
        {
            Assert.Equal("Connection 'c1' refused a call: maxOutputTokens 101 is above this connection's limit of 100.", warning);
            Assert.DoesNotContain("private text", warning);
        });
    }

    [Fact]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2026:Preferir JsonElement.Parse en lugar de JsonDocument.Parse(). RootElement", Justification = "<pendiente>")]
    public void ListModelsWithoutAnOperationIsAnsweredFromTheConnection()
    {
        var connection = EngineJsonReader.ReadConnection(Changed(Connection, d => d["tools"] = JsonNode.Parse("[\"list_models\"]"))).Value;
        var plugin = FactoryFor(Spec).Create(connection).Value;

        var plan = plugin.CreatePlan("list_models", JsonDocument.Parse("{}").RootElement, stream: false).Value;

        Assert.Null(plan.Request);
        Assert.Equal("m", (string)plan.LocalResult!["models"]![0]!["name"]!);
    }
}
