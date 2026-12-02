using System.Net;
using McpBridge.Domain.Trust.IpApprovals;
using McpBridge.SharedKernel.Identity;

namespace McpBridge.Domain.Tests.Trust.IpApprovals;

public class IpApprovalTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);
    private static readonly NodeId Home = new("mcpbridge://site-prod/home");

    private static IpApproval Pending(string address = "2001:db8:abcd:1234::5") =>
        IpApproval.Request(new ApprovalId("ap_1"), Home, IpPrefix.FromAddress(IPAddress.Parse(address)).Value, Now);

    [Fact]
    public void ApproveSetsExpiryAndRaisesEvent()
    {
        var a = Pending();
        Assert.True(a.Approve("op_1", Now, TimeSpan.FromDays(30)).IsSuccess);
        Assert.Equal(ApprovalStatus.Approved, a.Status);
        Assert.Equal(Now.AddDays(30), a.ExpiresAt);
        Assert.Contains(a.DomainEvents, e => e is IpPrefixApproved);
    }

    [Fact]
    public void CannotDecideTwice()
    {
        var a = Pending();
        a.Deny("op_1", Now);
        Assert.True(a.Approve("op_2", Now, TimeSpan.FromDays(30)).IsFailure);
    }

    [Fact]
    public void WidenedPrefixAppliesToThisNodeOnly()
    {
        var a = Pending();
        var wide = IpPrefix.Parse("2001:db8:abcd:1200::/56").Value;
        Assert.True(a.Approve("op_1", Now, TimeSpan.FromDays(30), wide).IsSuccess);
        Assert.True(a.Covers(Home, IPAddress.Parse("2001:db8:abcd:12aa::1")));
        Assert.False(a.Covers(new NodeId("mcpbridge://site-prod/other"), IPAddress.Parse("2001:db8:abcd:12aa::1")));
    }

    [Fact]
    public void ExpiresWhenDue()
    {
        var a = Pending();
        a.Approve("op_1", Now, TimeSpan.FromDays(30));
        Assert.False(a.ExpireIfDue(Now.AddDays(29)));
        Assert.True(a.ExpireIfDue(Now.AddDays(30)));
        Assert.Equal(ApprovalStatus.Expired, a.Status);
    }

    // TODO(L-14): move to PendingGateTests.
    [Theory]
    [InlineData(0, 0, GateDecision.Admit)]
    [InlineData(4, 10, GateDecision.RefusePrefixFull)]
    [InlineData(0, 256, GateDecision.RefuseTotalFull)]
    public void PendingGateLimits(int perPrefix, int total, GateDecision expected)
    {
        Assert.Equal(expected, new PendingGate().Check(perPrefix, total));
    }
}
