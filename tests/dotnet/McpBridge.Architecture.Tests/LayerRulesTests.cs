using NetArchTest.Rules;

namespace McpBridge.Architecture.Tests;

// TODO(E-2): add the missing Endpoints and Messaging pair, check other layers, block generic folders.
// TODO(C-10): use empty collection expressions instead of Array.Empty (IDE0301).
/// <summary>Constitution V and VI: layers point inward; contexts do not reach into each other's internals.</summary>
public class LayerRulesTests
{
    private static readonly System.Reflection.Assembly Domain = typeof(McpBridge.Domain.Trust.IpApprovals.IpPrefix).Assembly;
    private static readonly System.Reflection.Assembly Application = typeof(McpBridge.Application.DependencyInjection).Assembly;

    [Fact]
    public void DomainDependsOnNothingButTheSharedKernel()
    {
        var result = Types.InAssembly(Domain).ShouldNot()
            .HaveDependencyOnAny("McpBridge.Application", "McpBridge.Infrastructure", "McpBridge.Protocol", "Google.Protobuf", "Grpc", "Microsoft.Data.Sqlite", "Microsoft.AspNetCore", "Serilog")
            .GetResult();
        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? Array.Empty<string>()));
    }

    [Fact]
    public void ApplicationDoesNotDependOnInfrastructureOrProtobuf()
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
    public void DomainContextsAreIsolated(string context, string other)
    {
        // Channel -> Messaging is allowed (sessions use transport limits): see docs/architecture/context-map.md.
        var result = Types.InAssembly(Domain).That().ResideInNamespace($"McpBridge.Domain.{context}")
            .ShouldNot().HaveDependencyOn($"McpBridge.Domain.{other}")
            .GetResult();
        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? Array.Empty<string>()));
    }
}
