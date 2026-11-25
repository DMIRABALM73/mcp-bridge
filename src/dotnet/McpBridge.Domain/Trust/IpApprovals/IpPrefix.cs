using System.Net;
using System.Net.Sockets;
using McpBridge.SharedKernel.Results;

namespace McpBridge.Domain.Trust.IpApprovals;

public enum IpFamily { V4 = 1, V6 = 2 }

/// <summary>
/// An address prefix for whitelisting (spec 002). Default /32 for IPv4 and /64 for IPv6.
/// IPv4-mapped IPv6 addresses are normalised to IPv4; host bits are zeroed.
/// </summary>
public sealed record IpPrefix
{
    public const int DefaultV4Length = 32;
    public const int DefaultV6Length = 64;

    private IpPrefix(IpFamily family, byte[] network, int length)
    {
        Family = family;
        _network = network;
        Length = length;
    }

    private readonly byte[] _network;

    public IpFamily Family { get; }

    public ReadOnlyMemory<byte> Network => _network;

    public int Length { get; }

    public static Result<IpPrefix> FromAddress(IPAddress address, int? length = null)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        var family = address.AddressFamily switch
        {
            AddressFamily.InterNetwork => IpFamily.V4,
            AddressFamily.InterNetworkV6 => IpFamily.V6,
            _ => (IpFamily)0,
        };
        if (family == 0)
        {
            return Error.Validation("ip.family", "Only IPv4 and IPv6 are supported.");
        }

        var max = family == IpFamily.V4 ? 32 : 128;
        var len = length ?? (family == IpFamily.V4 ? DefaultV4Length : DefaultV6Length);
        if (len < 0 || len > max)
        {
            return Error.Validation("ip.length", $"Prefix length must be 0-{max}.");
        }

        var bytes = address.GetAddressBytes();
        Mask(bytes, len);
        return new IpPrefix(family, bytes, len);
    }

    public static Result<IpPrefix> Parse(string text)
    {
        var parts = text.Split('/', 2);
        if (!IPAddress.TryParse(parts[0], out var address))
        {
            return Error.Validation("ip.parse", $"Not an IP address: {parts[0]}");
        }
        int? len = null;
        if (parts.Length == 2)
        {
            if (!int.TryParse(parts[1], out var l))
            {
                return Error.Validation("ip.parse", $"Bad prefix length: {parts[1]}");
            }
            len = l;
        }
        return FromAddress(address, len);
    }

    public bool Contains(IPAddress address)
    {
        var other = FromAddress(address, Length);
        return other.IsSuccess && other.Value == this;
    }

    public bool Equals(IpPrefix? other) =>
        other is not null && Family == other.Family && Length == other.Length && _network.AsSpan().SequenceEqual(other._network);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Family);
        hash.Add(Length);
        hash.AddBytes(_network);
        return hash.ToHashCode();
    }

    public override string ToString() => $"{new IPAddress(_network)}/{Length}";

    private static void Mask(byte[] bytes, int length)
    {
        for (var i = 0; i < bytes.Length; i++)
        {
            var bitsInByte = Math.Clamp(length - (i * 8), 0, 8);
            bytes[i] &= (byte)(0xFF << (8 - bitsInByte));
        }
    }
}
