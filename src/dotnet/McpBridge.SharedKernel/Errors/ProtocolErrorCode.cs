namespace McpBridge.SharedKernel.Errors;

/// <summary>Protocol error codes; numeric values match <c>mcpbridge.v1.ErrorCode</c>.</summary>
public enum ProtocolErrorCode
{
    Unspecified = 0,
    Unauthenticated = 1,
    CertInvalid = 2,
    TrustPending = 3,
    IpPendingApproval = 4,
    IpDenied = 5,
    UnsupportedVersion = 6,
    PeerOffline = 7,
    E2eFailed = 8,
    ResumeRejected = 9,
    EndpointUnknown = 10,
    RateLimited = 11,
    MessageTooLarge = 12,
    DecompressLimit = 13,
    ReassemblyTimeout = 14,
    CrcMismatch = 15,
    Internal = 16,
}
