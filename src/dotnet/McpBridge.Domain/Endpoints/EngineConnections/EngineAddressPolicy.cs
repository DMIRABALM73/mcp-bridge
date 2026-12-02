using System.Net;
using System.Net.Sockets;
using McpBridge.SharedKernel.Results;

namespace McpBridge.Domain.Endpoints.EngineConnections;

/// <summary>
/// Which addresses and URLs an engine connection may use (ADR 0017). Loopback and private network by default.
/// A connection's opt-in adds other unicast addresses, but never cloud instance metadata.
/// </summary>
public static class EngineAddressPolicy
{
    // Single metadata addresses. fd00:ec2::/32 is matched as a range below.
    // TODO(C-14): express the address ranges with System.Net.IPNetwork; keep the shared address vectors passing.
    private static readonly IPAddress[] MetadataAddresses =
    [
        IPAddress.Parse("169.254.169.254"), IPAddress.Parse("169.254.170.2"), IPAddress.Parse("169.254.170.23"),
        IPAddress.Parse("169.254.0.23"), IPAddress.Parse("100.100.100.200"), IPAddress.Parse("168.63.129.16"), IPAddress.Parse("192.0.0.192"), IPAddress.Parse("fd20:ce::254"),
    ];

    private static readonly byte[] Nat64Prefix = [0x00, 0x64, 0xFF, 0x9B, 0, 0, 0, 0, 0, 0, 0, 0];

    private static IPAddress Unmapped(IPAddress address) => address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;

    public static bool IsAllowed(IPAddress address, bool allowNonPrivate = false, bool requireLocalNetwork = false)
    {
        var host = Unmapped(address);
        return !IsNeverAllowed(host)
            && (allowNonPrivate || IsPrivateOrLoopback(host))
            && (!requireLocalNetwork || IsLocalNetwork(host));
    }

    /// <summary>Plain http may leave the local network only in a development environment (ADR 0017).</summary>
    public static bool RequiresLocalNetwork(string scheme, bool development) => scheme == Uri.UriSchemeHttp && !development;

    /// <summary>
    /// Checks a configured engine URL. A host name passes here and is checked again, address by address,
    /// when the connection is opened.
    /// </summary>
    public static Result<Uri> ParseUrl(string text, bool allowNonPrivate = false, bool development = false)
    {
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || uri.Host.Length == 0)
        {
            return ErrorInfo.Validation("engine.url", "The engine URL must be an absolute http or https URL.");
        }

        if (uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0)
        {
            return ErrorInfo.Validation("engine.url", "The engine URL must not carry user info, a query or a fragment.");
        }

        if (IPAddress.TryParse(uri.DnsSafeHost, out var literal))
        {
            if (!IsAllowed(literal, allowNonPrivate))
            {
                return ErrorInfo.Validation("engine.address", $"{literal} is not an address this connection may use.");
            }

            if (!IsAllowed(literal, allowNonPrivate, RequiresLocalNetwork(uri.Scheme, development)))
            {
                return ErrorInfo.Validation("engine.transport", $"Plain http reaches only the local network outside development. Use https for {literal}.");
            }
        }

        return uri;
    }

    // Local network: this machine, private ranges, or the local link. Shared address space does not count.
    private static bool IsLocalNetwork(IPAddress host)
    {
        var b = host.GetAddressBytes();
        return IsPrivateOrLoopback(host)
            || (host.AddressFamily == AddressFamily.InterNetwork
                ? b[0] == 169 && b[1] == 254
                : b[0] == 0xFE && (b[1] & 0xC0) == 0x80);
    }

    private static bool IsPrivateOrLoopback(IPAddress address)
    {
        var b = address.GetAddressBytes();
        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            return b[0] is 127 or 10
                || (b[0] == 172 && b[1] is >= 16 and <= 31)
                || (b[0] == 192 && b[1] == 168);
        }

        return address.AddressFamily == AddressFamily.InterNetworkV6 && address.ScopeId == 0
            && (IPAddress.IPv6Loopback.Equals(address) || (b[0] & 0xFE) == 0xFC);
    }

    // Cloud metadata hands out credentials; the rest cannot be a single engine host. No opt-in covers these.
    private static bool IsNeverAllowed(IPAddress address)
    {
        var b = address.GetAddressBytes();
        if (MetadataAddresses.Any(m => m.GetAddressBytes().AsSpan().SequenceEqual(b)))
        {
            return true;
        }

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            return b[0] is 0 or >= 224;
        }

        var isCloudMetadataRange = b[0] == 0xFD && b[1] == 0x00 && b[2] == 0x0E && b[3] == 0xC2;

        // A NAT64 address reaches the IPv4 address in its last four bytes.
        var viaNat64 = b.AsSpan(0, 12).SequenceEqual(Nat64Prefix) && IsNeverAllowed(new IPAddress(b.AsSpan(12)));
        return isCloudMetadataRange || viaNat64 || b[0] == 0xFF || b.All(x => x == 0);
    }
}
