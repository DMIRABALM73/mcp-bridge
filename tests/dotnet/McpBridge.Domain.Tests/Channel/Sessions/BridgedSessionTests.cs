using McpBridge.Domain.Channel.Sessions;
using McpBridge.SharedKernel.Errors;

namespace McpBridge.Domain.Tests.Channel.Sessions;

public class BridgedSessionTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

    private static BridgedSession Accepted()
    {
        var s = new BridgedSession(new SessionAlias("s1"));
        s.Accept(new ChannelName("EMCH-ABCDEFGH"), Now);
        return s;
    }

    [Fact]
    public void Gap_in_seq_closes_with_e2e_failed()
    {
        var s = Accepted();
        Assert.True(s.RecordReceived(1, 10, Now).IsSuccess);
        var r = s.RecordReceived(3, 10, Now);
        Assert.Equal(ProtocolErrorCode.E2eFailed, r.Error!.Protocol);
        Assert.Equal(SessionState.Closed, s.State);
    }

    [Fact]
    public void Resume_inside_window_retransmits_from_peer_seq()
    {
        var s = Accepted();
        s.RecordSent(10); s.RecordSent(10); s.RecordSent(10);
        s.Suspend(Now, TimeSpan.FromSeconds(300));
        var r = s.Resume(peerLastReceivedSeq: 1, Now.AddSeconds(60));
        Assert.Equal(2UL, r.Value);
        Assert.Equal(SessionState.Accepted, s.State);
    }

    [Fact]
    public void Resume_after_window_is_rejected()
    {
        var s = Accepted();
        s.RecordSent(10);
        s.Suspend(Now, TimeSpan.FromSeconds(300));
        Assert.Equal(ProtocolErrorCode.ResumeRejected, s.Resume(0, Now.AddSeconds(301)).Error!.Protocol);
    }
}
