using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using McpBridge.Bridge.Host.Features.Listener;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace McpBridge.Bridge.Host.Tests.Features.Listener;

/// <summary>FR-003-14, FR-003-15: the bridge listener on a real loopback port, with its endpoint set in configuration as appsettings.json sets it.</summary>
public sealed class BridgeListenerTests : IAsyncLifetime, IDisposable
{
    // The server's default request body limit.
    private const int BodyLimit = 30_000_000;

    private readonly string _folder = Directory.CreateTempSubdirectory("mcpbridge-listener-").FullName;
    private readonly CancellationTokenSource _timeout = new(TimeSpan.FromSeconds(60));
    private X509Certificate2? _certificate;
    private WebApplication? _app;
    private Uri _address = null!;

    [Fact]
    public async Task AcceptsTls13OnAConfiguredEndpoint()
    {
        var negotiated = await HandshakeAsync(SslProtocols.Tls13);

        Assert.Equal(SslProtocols.Tls13, negotiated);
    }

    [Fact]
    public async Task RefusesTls12OnAConfiguredEndpoint()
    {
        var failure = await Record.ExceptionAsync(() => HandshakeAsync(SslProtocols.Tls12));

        Assert.True(failure is AuthenticationException or IOException, $"TLS 1.2 was not refused: {failure?.GetType().Name ?? "the handshake succeeded"}");
    }

    [Theory]
    [InlineData(BodyLimit, HttpStatusCode.OK)]
    [InlineData(BodyLimit + 1, HttpStatusCode.RequestEntityTooLarge)]
    public async Task KeepsTheRequestBodyLimit(int length, HttpStatusCode expected)
    {
        using var client = CreateClient(HttpVersion.Version20);
        using var content = new ByteArrayContent(new byte[length]);

        using var response = await client.PostAsync(new Uri(_address, "/body"), content, _timeout.Token);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task RefusesHttp11()
    {
        using var client = CreateClient(HttpVersion.Version11);

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(new Uri(_address, "/body"), _timeout.Token));
    }

    public async Task InitializeAsync()
    {
        _certificate = CreateCertificate();
        var password = Guid.NewGuid().ToString("N");
        var certificatePath = Path.Combine(_folder, "listener-test.pfx");
        await File.WriteAllBytesAsync(certificatePath, _certificate.Export(X509ContentType.Pfx, password), _timeout.Token);

        // An empty content root, so that no appsettings.json of a host is picked up.
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = _folder });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Kestrel:Endpoints:Bridge:Url"] = "https://127.0.0.1:0",
            ["Kestrel:Certificates:Default:Path"] = certificatePath,
            ["Kestrel:Certificates:Default:Password"] = password,
        });
        builder.WebHost.ConfigureKestrel(BridgeListener.Configure);

        _app = builder.Build();
        _app.MapPost("/body", async (HttpRequest request) =>
        {
            await request.Body.CopyToAsync(Stream.Null, request.HttpContext.RequestAborted);
            return Results.Ok();
        });
        await _app.StartAsync(_timeout.Token);
        _address = new Uri(_app.Urls.Single());
    }

    public async Task DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }

        Directory.Delete(_folder, recursive: true);
    }

    public void Dispose()
    {
        _certificate?.Dispose();
        _timeout.Dispose();
    }

    private async Task<SslProtocols> HandshakeAsync(SslProtocols offered)
    {
        using var socket = new TcpClient();
        await socket.ConnectAsync(IPAddress.Loopback, _address.Port, _timeout.Token);
        await using var tls = new SslStream(socket.GetStream());
        await tls.AuthenticateAsClientAsync(
            new SslClientAuthenticationOptions
            {
                TargetHost = "localhost",
                EnabledSslProtocols = offered,
                ApplicationProtocols = [SslApplicationProtocol.Http2],
                RemoteCertificateValidationCallback = IsTestCertificate,
            },
            _timeout.Token);

        return tls.SslProtocol;
    }

    private HttpClient CreateClient(Version version)
    {
        var handler = new SocketsHttpHandler
        {
            SslOptions = new SslClientAuthenticationOptions { RemoteCertificateValidationCallback = IsTestCertificate },
        };

        return new HttpClient(handler) { DefaultRequestVersion = version, DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact };
    }

    // The test certificate is self-signed, so the client accepts exactly that certificate and no other.
    private bool IsTestCertificate(object sender, X509Certificate? certificate, X509Chain? chain, SslPolicyErrors errors) =>
        certificate is not null && certificate.GetRawCertData().AsSpan().SequenceEqual(_certificate!.RawData);

    private static X509Certificate2 CreateCertificate()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256);
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName("localhost");
        names.AddIpAddress(IPAddress.Loopback);
        request.CertificateExtensions.Add(names.Build());

        return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddHours(1));
    }
}
