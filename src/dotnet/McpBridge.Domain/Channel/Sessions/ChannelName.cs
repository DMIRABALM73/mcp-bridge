using McpBridge.SharedKernel.Encoding;

namespace McpBridge.Domain.Channel.Sessions;

/// <summary>Per-session channel name: "EMCH-" + first 8 base32 characters of the E2E handshake hash (FR-004-04).</summary>
public readonly record struct ChannelName(string Value)
{
    public const string Prefix = "EMCH-";

    public static ChannelName FromHandshakeHash(ReadOnlySpan<byte> handshakeHash)
    {
        if (handshakeHash.Length < 5)
        {
            throw new ArgumentException("Need at least 5 bytes for 8 base32 characters.", nameof(handshakeHash));
        }
        return new ChannelName(Prefix + Base32.Encode(handshakeHash[..5]));
    }

    public override string ToString() => Value;
}
