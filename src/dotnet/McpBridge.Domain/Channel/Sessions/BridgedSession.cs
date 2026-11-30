using McpBridge.Domain.Messaging.Limits;
using McpBridge.SharedKernel.Errors;
using McpBridge.SharedKernel.Primitives;
using McpBridge.SharedKernel.Results;

// TODO(L-13): one top-level type per file (decision D-2).
namespace McpBridge.Domain.Channel.Sessions;

public enum SessionState { Handshaking, Accepted, Suspended, Closed }

public sealed record SessionAccepted(SessionAlias Alias, ChannelName Channel, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record SessionSuspended(SessionAlias Alias, DateTimeOffset KeysHeldUntil, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record SessionResumed(SessionAlias Alias, ulong RetransmitFromSeq, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record SessionClosed(SessionAlias Alias, ProtocolErrorCode Reason, DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>End-to-end session state on one endpoint (spec 004). The bridge never holds one of these.</summary>
public sealed class BridgedSession : AggregateRoot<SessionAlias>
{
    public const ulong RekeyBytes = 1UL << 30; // 1 GiB per direction

    // TODO(C-10): primary constructor candidate (IDE0290).
    public BridgedSession(SessionAlias alias) : base(alias) { }

    public SessionState State { get; private set; } = SessionState.Handshaking;

    public ChannelName? Channel { get; private set; }

    public ulong NextSendSeq { get; private set; } = 1;

    public ulong LastReceivedSeq { get; private set; }

    public ulong MessagesSinceRekey { get; private set; }

    public ulong BytesSinceRekey { get; private set; }

    public DateTimeOffset? KeysHeldUntil { get; private set; }

    public void Accept(ChannelName channel, DateTimeOffset now)
    {
        State = SessionState.Accepted;
        Channel = channel;
        Raise(new SessionAccepted(Id, channel, now));
    }

    public ulong RecordSent(int bytes)
    {
        MessagesSinceRekey++;
        BytesSinceRekey += (ulong)bytes;
        return NextSendSeq++;
    }

    /// <summary>Sequence numbers must arrive exactly in order; a gap or repeat is E2E_FAILED (FR-004-05).</summary>
    public Result RecordReceived(ulong seq, int bytes, DateTimeOffset now)
    {
        if (seq != LastReceivedSeq + 1)
        {
            Close(ProtocolErrorCode.E2eFailed, now);
            return Result.Failure(ErrorInfo.FromProtocol(ProtocolErrorCode.E2eFailed, $"Expected seq {LastReceivedSeq + 1}, got {seq}."));
        }
        LastReceivedSeq = seq;
        MessagesSinceRekey++;
        BytesSinceRekey += (ulong)bytes;
        return Result.Success();
    }

    // TODO(SEC-05): counters add both directions; FR-004-07 sets the 2^20 message and 1 GiB limits per direction.
    public bool NeedsRekey(TransportLimits limits) =>
        MessagesSinceRekey >= limits.RekeyAfterMessages || BytesSinceRekey >= RekeyBytes;

    public void Rekeyed(ChannelName newChannel)
    {
        Channel = newChannel;
        MessagesSinceRekey = 0;
        BytesSinceRekey = 0;
    }

    public void Suspend(DateTimeOffset now, TimeSpan resumeWindow)
    {
        if (State != SessionState.Accepted)
        {
            return;
        }

        State = SessionState.Suspended;
        KeysHeldUntil = now + resumeWindow;
        Raise(new SessionSuspended(Id, KeysHeldUntil.Value, now));
    }

    /// <summary>Handle the peer's sealed Resume; returns the seq to retransmit from.</summary>
    public Result<ulong> Resume(ulong peerLastReceivedSeq, DateTimeOffset now)
    {
        if (State != SessionState.Suspended || KeysHeldUntil is null || now > KeysHeldUntil)
        {
            Close(ProtocolErrorCode.ResumeRejected, now);
            return ErrorInfo.FromProtocol(ProtocolErrorCode.ResumeRejected, "Resume window expired or session not suspended.");
        }
        if (peerLastReceivedSeq >= NextSendSeq)
        {
            Close(ProtocolErrorCode.E2eFailed, now);
            return ErrorInfo.FromProtocol(ProtocolErrorCode.E2eFailed, "Peer claims a seq we never sent.");
        }
        State = SessionState.Accepted;
        KeysHeldUntil = null;
        var retransmitFrom = peerLastReceivedSeq + 1;
        Raise(new SessionResumed(Id, retransmitFrom, now));
        return retransmitFrom;
    }

    public void Close(ProtocolErrorCode reason, DateTimeOffset now)
    {
        if (State == SessionState.Closed)
        {
            return;
        }

        State = SessionState.Closed;
        Raise(new SessionClosed(Id, reason, now));
    }
}
