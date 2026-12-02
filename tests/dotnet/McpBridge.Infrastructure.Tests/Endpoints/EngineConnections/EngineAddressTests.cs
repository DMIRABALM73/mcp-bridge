using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using McpBridge.Domain.Endpoints.EngineConnections;
using McpBridge.Infrastructure.Endpoints.EngineConnections;
using McpBridge.Infrastructure.Endpoints.EnginePlugins;

namespace McpBridge.Infrastructure.Tests.Endpoints.EngineConnections;

/// <summary>FR-008-03, ADR 0017: loopback or private network only, checked again when the connection opens.</summary>
public class EngineAddressTests
{
    private static readonly JsonNode Vectors = JsonNode.Parse(File.ReadAllText(Repository.PathTo("testvectors/engine/address-policy.json")))!;

    private static TheoryData<string> Strings(JsonNode list) => [.. list.AsArray().Select(v => (string)v!)];

    public static TheoryData<string> Allowed() => Strings(Vectors["allowed"]!);

    public static TheoryData<string> OptInOnly() => Strings(Vectors["optInOnly"]!);

    public static TheoryData<string> Never() => Strings(Vectors["never"]!);

    public static TheoryData<string> AllowedUrls() => Strings(Vectors["urls"]!["allowed"]!);

    public static TheoryData<string> OptInOnlyUrls() => Strings(Vectors["urls"]!["optInOnly"]!);

    public static TheoryData<string> NeverUrls() => Strings(Vectors["urls"]!["never"]!);

    public static TheoryData<string> DevelopmentOnlyUrls() => Strings(Vectors["urls"]!["plainHttpNeedsDevelopment"]!);

    public static TheoryData<string> LocalNetwork() => Strings(Vectors["plainHttp"]!["localNetwork"]!);

    public static TheoryData<string> OutsideLocalNetwork() => Strings(Vectors["plainHttp"]!["needsDevelopment"]!);

    [Theory]
    [MemberData(nameof(LocalNetwork))]
    public void PlainHttpReachesTheLocalNetwork(string address) =>
        Assert.True(EngineAddressPolicy.IsAllowed(IPAddress.Parse(address), allowNonPrivate: true, requireLocalNetwork: true));

    [Theory]
    [MemberData(nameof(OutsideLocalNetwork))]
    public void PlainHttpDoesNotLeaveTheLocalNetworkOutsideDevelopment(string address)
    {
        Assert.False(EngineAddressPolicy.IsAllowed(IPAddress.Parse(address), allowNonPrivate: true, requireLocalNetwork: true));
        Assert.True(EngineAddressPolicy.IsAllowed(IPAddress.Parse(address), allowNonPrivate: true));
    }

    [Theory]
    [MemberData(nameof(DevelopmentOnlyUrls))]
    public void PublicPlainHttpNeedsDevelopmentAndTheOptIn(string url)
    {
        Assert.Equal("engine.transport", EngineAddressPolicy.ParseUrl(url, allowNonPrivate: true).Error!.Code);
        Assert.True(EngineAddressPolicy.ParseUrl(url, allowNonPrivate: true, development: true).IsSuccess);
        Assert.True(EngineAddressPolicy.ParseUrl(url, development: true).IsFailure);
    }

    [Theory]
    [InlineData("http", false, false)]
    [InlineData("http", true, true)]
    [InlineData("https", false, true)]
    public async Task TheConnectTimeCheckAppliesTheTransportRule(string scheme, bool development, bool reaches)
    {
        var requireLocal = EngineAddressPolicy.RequiresLocalNetwork(scheme, development);

        var result = await GuardedEngineHttpHandler.ResolveAllowedAsync(
            "engine.example", (_, _) => Task.FromResult(new[] { IPAddress.Parse("8.8.8.8") }), allowNonPrivate: true, requireLocal);

        Assert.Equal(reaches, result.IsSuccess);
    }

    // TODO(IP6-04): no test connects through the handler over IPv6.
    [Fact]
    public async Task TheHandlerRefusesPublicPlainHttpOutsideDevelopment()
    {
        using var http = new HttpClient(GuardedEngineHttpHandler.Create(
            allowNonPrivate: true, resolve: (_, _) => Task.FromResult(new[] { IPAddress.Parse("8.8.8.8") })));

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => http.GetAsync(new Uri("http://engine.example:8000/")));

        Assert.Contains("addresses this connection may use", error.ToString());
    }

    [Fact]
    public void TheConnectionDocumentCannotDeclareDevelopment() =>
        Assert.True(EngineJsonReader.ReadConnection(ConnectionJson("http://127.0.0.1:8000", ", \"development\": true")).IsFailure);

    [Theory]
    [MemberData(nameof(Allowed))]
    public void AllowsLoopbackAndPrivateAddresses(string address)
    {
        Assert.True(EngineAddressPolicy.IsAllowed(IPAddress.Parse(address)));
        Assert.True(EngineAddressPolicy.IsAllowed(IPAddress.Parse(address), allowNonPrivate: true));
    }

    [Theory]
    [MemberData(nameof(OptInOnly))]
    public void AllowsOtherUnicastAddressesOnlyWithTheOptIn(string address)
    {
        Assert.False(EngineAddressPolicy.IsAllowed(IPAddress.Parse(address)));
        Assert.True(EngineAddressPolicy.IsAllowed(IPAddress.Parse(address), allowNonPrivate: true));
    }

    [Theory]
    [MemberData(nameof(Never))]
    public void RefusesMetadataAndNonHostAddressesEvenWithTheOptIn(string address)
    {
        Assert.False(EngineAddressPolicy.IsAllowed(IPAddress.Parse(address)));
        Assert.False(EngineAddressPolicy.IsAllowed(IPAddress.Parse(address), allowNonPrivate: true));
    }

    [Theory]
    [MemberData(nameof(AllowedUrls))]
    public void AcceptsEngineUrls(string url) => Assert.True(EngineAddressPolicy.ParseUrl(url).IsSuccess);

    [Theory]
    [MemberData(nameof(OptInOnlyUrls))]
    public void AcceptsOtherEngineUrlsOnlyWithTheOptIn(string url)
    {
        Assert.True(EngineAddressPolicy.ParseUrl(url).IsFailure);
        Assert.True(EngineAddressPolicy.ParseUrl(url, allowNonPrivate: true).IsSuccess);
    }

    [Theory]
    [MemberData(nameof(NeverUrls))]
    public void RefusesEngineUrlsEvenWithTheOptIn(string url)
    {
        Assert.True(EngineAddressPolicy.ParseUrl(url).IsFailure);
        Assert.True(EngineAddressPolicy.ParseUrl(url, allowNonPrivate: true).IsFailure);
    }

    private static string ConnectionJson(string url, string extra) =>
        $$"""
        { "id": "c1", "plugin": "p", "engineUrl": "{{url}}", "models": ["m"], "tools": ["chat"],
          "limits": { "maxConcurrent": 1, "maxQueue": 0, "maxRequestSeconds": 30 }{{extra}} }
        """;

    [Theory]
    [InlineData("http://127.0.0.1:8000", false, 0)]
    [InlineData("https://192.168.1.5:8000", false, 0)]
    [InlineData("http://192.168.1.5:8000", false, 1)]
    [InlineData("https://8.8.8.8", true, 1)]
    public void TheOptInIsOffUnlessSetAndIsWarnedAbout(string url, bool optIn, int warnings)
    {
        var extra = optIn ? ", \"allowNonPrivateAddresses\": true" : string.Empty;

        var connection = EngineJsonReader.ReadConnection(ConnectionJson(url, extra)).Value;

        Assert.Equal(optIn, connection.AllowNonPrivateAddresses);
        Assert.Equal(warnings, connection.StartWarnings().Count);
    }

    [Theory]
    [InlineData("")]
    [InlineData(", \"allowNonPrivateAddresses\": false")]
    [InlineData(", \"allowNonPrivateAddresses\": \"true\"")]
    [InlineData(", \"allowNonPrivateAddresses\": 1")]
    public void APublicEngineIsRefusedUnlessTheOptInIsTheBooleanTrue(string extra) =>
        Assert.True(EngineJsonReader.ReadConnection(ConnectionJson("https://8.8.8.8", extra)).IsFailure);

    [Theory]
    [InlineData(true, false, "10.0.0.5", "192.168.1.9")]
    [InlineData(false, false, "10.0.0.5", "8.8.8.8")]
    [InlineData(true, true, "10.0.0.5", "8.8.8.8")]
    [InlineData(false, true, "8.8.8.8", "169.254.169.254")]
    [InlineData(false, true)]
    public async Task EveryResolvedAddressMustBeAllowed(bool expected, bool allowNonPrivate, params string[] resolved)
    {
        var result = await GuardedEngineHttpHandler.ResolveAllowedAsync(
            "engine.internal", (_, _) => Task.FromResult(resolved.Select(IPAddress.Parse).ToArray()), allowNonPrivate);

        Assert.Equal(expected, result.IsSuccess);
    }

    [Fact]
    public async Task ConnectsToAnAllowedAddressAndDoesNotFollowRedirects()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var server = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync();
            await using var stream = client.GetStream();
            _ = await stream.ReadAsync(new byte[4096]);
            await stream.WriteAsync(Encoding.ASCII.GetBytes(
                "HTTP/1.1 302 Found\r\nLocation: http://8.8.8.8/\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"));
        });
        using var http = new HttpClient(GuardedEngineHttpHandler.Create(resolve: (_, _) => Task.FromResult(new[] { IPAddress.Loopback })));

        using var response = await http.GetAsync(new Uri($"http://engine.internal:{port}/"));
        await server;

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
    }

    [Fact]
    public async Task RefusesAHostNameThatResolvesToAPublicAddress()
    {
        using var http = new HttpClient(GuardedEngineHttpHandler.Create(resolve: (_, _) => Task.FromResult(new[] { IPAddress.Parse("8.8.8.8") })));

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => http.GetAsync(new Uri("http://engine.internal:8000/")));

        Assert.Contains("addresses this connection may use", error.ToString());
    }
}
