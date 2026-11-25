using McpBridge.Domain.Channel.Sessions;

namespace McpBridge.Domain.Tests.Channel.Sessions;

public class ChannelNameTests
{
    [Fact]
    public void Uses_first_8_base32_characters_of_the_handshake_hash()
    {
        // 0x00 0x44 0x32 0x14 0xC7 -> RFC 4648 base32 "ABCDEFGH"
        var hash = new byte[32];
        new byte[] { 0x00, 0x44, 0x32, 0x14, 0xC7 }.CopyTo(hash, 0);
        Assert.Equal("EMCH-ABCDEFGH", ChannelName.FromHandshakeHash(hash).Value);
    }
}
