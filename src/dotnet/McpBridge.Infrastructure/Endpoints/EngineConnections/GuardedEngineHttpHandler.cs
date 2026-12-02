using System.Net;
using System.Net.Sockets;
using McpBridge.Domain.Endpoints.EngineConnections;
using McpBridge.SharedKernel.Results;

namespace McpBridge.Infrastructure.Endpoints.EngineConnections;

/// <summary>
/// The only HTTP handler for engine calls (ADR 0017): no redirects, no proxy, and every resolved address is
/// checked before the socket connects to one of those same addresses, which blocks DNS rebinding.
/// </summary>
public static class GuardedEngineHttpHandler
{
    /// <summary>One handler per connection, so one connection's opt-in never applies to another's pooled sockets.</summary>
    public static SocketsHttpHandler Create(
        bool allowNonPrivate = false, Func<string, CancellationToken, Task<IPAddress[]>>? resolve = null, bool development = false)
    {
        resolve ??= Dns.GetHostAddressesAsync;
        return new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseProxy = false,
            ConnectCallback = async (context, cancellationToken) =>
            {
                var requireLocal = EngineAddressPolicy.RequiresLocalNetwork(context.InitialRequestMessage.RequestUri!.Scheme, development);
                var addresses = await ResolveAllowedAsync(context.DnsEndPoint.Host, resolve, allowNonPrivate, requireLocal, cancellationToken);
                if (addresses.IsFailure)
                {
                    throw new HttpRequestException(addresses.Error!.Message);
                }

                // TODO(IP6-03): keep IPv6, but this drops the IPv4 fallback. new Socket(SocketType.Stream, ProtocolType.Tcp) is dual-mode IPv6 where supported.
                var socket = new Socket(AddressFamily.InterNetworkV6, SocketType.Stream, ProtocolType.Tcp)
                {
                    DualMode = true,
                    NoDelay = true,
                };
                try
                {
                    await socket.ConnectAsync(addresses.Value, context.DnsEndPoint.Port, cancellationToken);
                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch
                {
                    socket.Dispose();
                    throw;
                }
            },
        };
    }

    /// <summary>All of a host's addresses must be allowed; one public address refuses the whole host.</summary>
    public static async Task<Result<IPAddress[]>> ResolveAllowedAsync(
        string host, Func<string, CancellationToken, Task<IPAddress[]>> resolve, bool allowNonPrivate = false,
        bool requireLocalNetwork = false, CancellationToken cancellationToken = default)
    {
        var name = host.Trim('[', ']');
        var addresses = IPAddress.TryParse(name, out var literal) ? [literal] : await resolve(name, cancellationToken);
        return addresses.Length > 0 && addresses.All(address => EngineAddressPolicy.IsAllowed(address, allowNonPrivate, requireLocalNetwork))
            ? addresses
            : ErrorInfo.Validation("engine.address", $"'{host}' does not resolve only to addresses this connection may use.");
    }
}
