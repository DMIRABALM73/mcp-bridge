using System.Security.Authentication;
using Microsoft.AspNetCore.Server.Kestrel.Core;

namespace McpBridge.Bridge.Host.Features.Listener;

/// <summary>Transport settings of the bridge's listener. TLS here is transport only; it is never identity.</summary>
public static class BridgeListener
{
    public static void Configure(KestrelServerOptions kestrel)
    {
        ArgumentNullException.ThrowIfNull(kestrel);

        kestrel.ConfigureHttpsDefaults(https => https.SslProtocols = SslProtocols.Tls13);
        kestrel.ConfigureEndpointDefaults(endpoint => endpoint.Protocols = HttpProtocols.Http2);

        // Raised from the default of 100 to match max_streams. This cap alone does not stop stream reset floods.
        kestrel.Limits.Http2.MaxStreamsPerConnection = 256;
    }
}
