using System.Text.Json;
using System.Text.Json.Nodes;
using McpBridge.Application.Endpoints.EnginePlugins.Ports;
using McpBridge.Domain.Endpoints.EngineConnections;
using McpBridge.Infrastructure.Endpoints.EnginePlugins;

namespace McpBridge.Infrastructure.Tests.Endpoints.EnginePlugins;

/// <summary>FR-008-13..20: the shipped plugin specs against the vectors shared with the Node stack.</summary>
#pragma warning disable CA2026 // Preferir JsonElement.Parse en lugar de JsonDocument.Parse(). RootElement
public class EnginePluginVectorTests
{
    private static readonly JsonObject Vectors = (JsonObject)JsonNode.Parse(File.ReadAllText(Repository.PathTo("testvectors/engine/plugin-calls.json")))!;

    public static TheoryData<string> CallNames() => [.. Vectors["calls"]!.AsArray().Select(c => (string)c!["name"]!)];

    public static TheoryData<string> ReplyNames() => [.. Vectors["replies"]!.AsArray().Select(c => (string)c!["name"]!)];

    private static JsonObject Case(string list, string name) => (JsonObject)Vectors[list]!.AsArray().Single(c => (string)c!["name"]! == name)!;

    private static JsonElement Element(JsonNode node) => JsonDocument.Parse(node.ToJsonString()).RootElement;

    [Theory]
    [MemberData(nameof(CallNames))]
    public void TranslatesOrRefusesEachCall(string name)
    {
        var @case = Case("calls", name);

        var plan = Plugin((string)@case["connection"]!)
            .CreatePlan((string)@case["tool"]!, Element(@case["arguments"]!), (bool?)@case["stream"] ?? false);

        if (@case["error"] is { } error)
        {
            Assert.True(plan.IsFailure, "expected a refusal");
            Assert.Equal((string)error!, plan.Error!.Code);
            return;
        }

        var expected = @case["request"]!;
        var request = plan.Value.Request!;
        Assert.Equal((string)expected["method"]!, request.Method);
        Assert.Equal((string)expected["path"]!, request.RelativePath);
        Assert.True(JsonNode.DeepEquals(expected["body"], request.Body), request.Body?.ToJsonString() ?? "(no body)");
    }

    [Theory]
    [MemberData(nameof(ReplyNames))]
    public void ReadsOrRefusesEachReply(string name)
    {
        var @case = Case("replies", name);
        Assert.True(EngineToolNames.TryParse((string)@case["tool"]!, out var tool));

        var reply = Plugin((string)@case["connection"]!).ReadReply(tool, Element(@case["body"]!));

        if (@case["error"] is { } error)
        {
            Assert.True(reply.IsFailure, "expected a refusal");
            Assert.Equal((string)error!, reply.Error!.Code);
            return;
        }

        Assert.True(JsonNode.DeepEquals(@case["result"], reply.Value), reply.Value.ToJsonString());
    }

    private static IEnginePlugin Plugin(string connectionName)
    {
        var connection = EngineJsonReader.ReadConnection(Vectors["connections"]![connectionName]!.ToJsonString());
        var factory = EnginePluginFactory.FromDirectory(Repository.PathTo("plugins/engines"));
        return factory.Value.Create(connection.Value).Value;
    }
}
