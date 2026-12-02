// TODO(L-13): one top-level type per file (decision D-2).
namespace McpBridge.SharedKernel.Errors;

public enum ErrorScope { Connection, Session, Message, Any }

/// <summary>What a receiving node MUST do for each code (protocol: Error codes and required actions).</summary>
public sealed record ErrorAction(ProtocolErrorCode Code, ErrorScope Scope, bool Fatal, string Action);

public static class ErrorActions
{
    // TODO(C-3): use FrozenDictionary; this one can be cast back and changed.
    // TODO(C-9): no references; link to a task or delete.
    public static readonly IReadOnlyDictionary<ProtocolErrorCode, ErrorAction> Table = new Dictionary<ProtocolErrorCode, ErrorAction>
    {
        [ProtocolErrorCode.Unauthenticated] = new(ProtocolErrorCode.Unauthenticated, ErrorScope.Connection, true, "Close; log; back off 1 s doubling to 5 min"),
        [ProtocolErrorCode.CertInvalid] = new(ProtocolErrorCode.CertInvalid, ErrorScope.Connection, true, "Close; log; do not retry until config or certificate changes"),
        [ProtocolErrorCode.TrustPending] = new(ProtocolErrorCode.TrustPending, ErrorScope.Connection, false, "Show warning to operator; wait up to 60 s, then close and retry later"),
        [ProtocolErrorCode.IpPendingApproval] = new(ProtocolErrorCode.IpPendingApproval, ErrorScope.Connection, false, "Show pending state; retry every 30 s up to the approval TTL"),
        [ProtocolErrorCode.IpDenied] = new(ProtocolErrorCode.IpDenied, ErrorScope.Connection, true, "Close; do not retry from this prefix until an operator changes it"),
        [ProtocolErrorCode.UnsupportedVersion] = new(ProtocolErrorCode.UnsupportedVersion, ErrorScope.Connection, true, "Close; report the versions and features both sides offered"),
        [ProtocolErrorCode.PeerOffline] = new(ProtocolErrorCode.PeerOffline, ErrorScope.Session, true, "Keep session keys; retry resume with backoff for resume_window_seconds"),
        [ProtocolErrorCode.E2eFailed] = new(ProtocolErrorCode.E2eFailed, ErrorScope.Session, true, "Drop session keys; close MCP connection; log as security event"),
        [ProtocolErrorCode.ResumeRejected] = new(ProtocolErrorCode.ResumeRejected, ErrorScope.Session, true, "Drop session keys; MCP client reconnects from initialize"),
        [ProtocolErrorCode.EndpointUnknown] = new(ProtocolErrorCode.EndpointUnknown, ErrorScope.Session, true, "Refresh ListEndpoints; surface to the EC"),
        [ProtocolErrorCode.RateLimited] = new(ProtocolErrorCode.RateLimited, ErrorScope.Message, false, "Back off per retry_after_ms"),
        [ProtocolErrorCode.MessageTooLarge] = new(ProtocolErrorCode.MessageTooLarge, ErrorScope.Message, false, "Drop the message; return an MCP error for that request"),
        [ProtocolErrorCode.DecompressLimit] = new(ProtocolErrorCode.DecompressLimit, ErrorScope.Message, false, "Drop the message; return an MCP error for that request"),
        [ProtocolErrorCode.ReassemblyTimeout] = new(ProtocolErrorCode.ReassemblyTimeout, ErrorScope.Message, false, "Drop partial chunks; retransmit from last acked seq"),
        [ProtocolErrorCode.CrcMismatch] = new(ProtocolErrorCode.CrcMismatch, ErrorScope.Message, false, "Drop the message; request retransmission once, then return an MCP error"),
        [ProtocolErrorCode.Internal] = new(ProtocolErrorCode.Internal, ErrorScope.Any, false, "Log with correlation id; close session if fatal"),
    };
}
