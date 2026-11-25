using System.Net;
using McpBridge.Domain.Trust.IpApprovals;

namespace McpBridge.Domain.Tests.Trust.IpApprovals;

public class IpPrefixTests
{
    [Theory]
    [InlineData("203.0.113.7", "203.0.113.7/32")]
    [InlineData("2001:db8:abcd:12:1:2:3:4", "2001:db8:abcd:12::/64")]
    [InlineData("::ffff:198.51.100.9", "198.51.100.9/32")]
    public void Defaults_and_normalisation(string address, string expected)
    {
        var prefix = IpPrefix.FromAddress(IPAddress.Parse(address));
        Assert.True(prefix.IsSuccess);
        Assert.Equal(expected, prefix.Value.ToString());
    }

    [Fact]
    public void Host_bits_are_zeroed_and_contains_works()
    {
        var prefix = IpPrefix.Parse("2001:db8:abcd:1234::99/56").Value;
        Assert.Equal("2001:db8:abcd:1200::/56", prefix.ToString());
        Assert.True(prefix.Contains(IPAddress.Parse("2001:db8:abcd:12ff::1")));
        Assert.False(prefix.Contains(IPAddress.Parse("2001:db8:abcd:1300::1")));
    }

    [Fact]
    public void Rejects_out_of_range_length()
    {
        Assert.True(IpPrefix.FromAddress(IPAddress.Parse("10.0.0.1"), 33).IsFailure);
    }

    [Fact]
    public void Equal_prefixes_are_equal()
    {
        Assert.Equal(IpPrefix.Parse("10.1.2.3/24").Value, IpPrefix.Parse("10.1.2.200/24").Value);
    }
}
