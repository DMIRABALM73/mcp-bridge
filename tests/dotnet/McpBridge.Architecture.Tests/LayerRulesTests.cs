using NetArchTest.Rules;

namespace McpBridge.Architecture.Tests;

/// <summary>Constitution V and VI: layers point inward; contexts do not reach into each other's internals.</summary>
public class LayerRulesTests
{
    private static readonly System.Reflection.Assembly Domain = typeof(McpBridge.Domain.Trust.IpApprovals.IpPrefix).Assembly;
    private static readonly System.Reflection.Assembly Application = typeof(McpBridge.Application.DependencyInjection).Assembly;

    [Fact]
    public void Domain_depends_on_nothing_but_the_shared_kernel()
    {
        var result = Types.InAssembly(Domain).ShouldNot()
            .HaveDependencyOnAny("McpBridge.Application", "McpBridge.Infrastructure", "McpBridge.Protocol", "Google.Protobuf", "Grpc", "Microsoft.Data.Sqlite", "Microsoft.AspNetCore", "Serilog")
            .GetResult();
        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? Array.Empty<string>()));
    }

    [Fact]
    public void Application_does_not_depend_on_infrastructure_or_protobuf()
    {
        var result = Types.InAssembly(Application).ShouldNot()
            .HaveDependencyOnAny("McpBridge.Infrastructure", "McpBridge.Protocol", "Google.Protobuf", "Grpc", "Microsoft.Data.Sqlite")
            .GetResult();
        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? Array.Empty<string>()));
    }

    [Theory]
    [InlineData("Trust", "Channel")]
    [InlineData("Trust", "Messaging")]
    [InlineData("Trust", "Endpoints")]
    [InlineData("Trust", "Operations")]
    [InlineData("Channel", "Trust")]
    [InlineData("Channel", "Endpoints")]
    [InlineData("Channel", "Operations")]
    [InlineData("Messaging", "Trust")]
    [InlineData("Messaging", "Channel")]
    [InlineData("Messaging", "Endpoints")]
    [InlineData("Messaging", "Operations")]
    [InlineData("Endpoints", "Trust")]
    [InlineData("Endpoints", "Channel")]
    [InlineData("Endpoints", "Operations")]
    [InlineData("Operations", "Trust")]
    [InlineData("Operations", "Channel")]
    [InlineData("Operations", "Messaging")]
    [InlineData("Operations", "Endpoints")]
    public void Domain_contexts_are_isolated(string context, string other)
    {
        // Channel -> Messaging is allowed (sessions use transport limits): see docs/architecture/context-map.md.
        var result = Types.InAssembly(Domain).That().ResideInNamespace($"McpBridge.Domain.{context}")
            .ShouldNot().HaveDependencyOn($"McpBridge.Domain.{other}")
            .GetResult();
        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? Array.Empty<string>()));
    }
}
