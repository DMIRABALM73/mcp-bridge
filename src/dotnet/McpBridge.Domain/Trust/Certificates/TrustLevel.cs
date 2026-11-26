namespace McpBridge.Domain.Trust.Certificates;

/// <summary>Numeric values match <c>mcpbridge.v1.TrustLevel</c>.</summary>
public enum TrustLevel
{
    Unspecified = 0,
    Pinned = 1,
    CaTrusted = 2,
    PrivateCa = 3,
    Warn = 4,
    Reject = 5
}

/// <summary>Numeric values match <c>mcpbridge.v1.TrustReason</c>; the rest are domain-only reasons for REJECT.</summary>
public enum TrustReason
{
    Unspecified = 0,
    SelfSigned = 1,
    UnknownCa = 2,
    ExpiresSoon = 3,
    WeakKey = 4,
    PinRotated = 5,
    Expired = 100,
    Revoked = 101,
    DeploymentMismatch = 102,
    NodeIdMismatch = 103,
    PinChangedWithoutNotice = 104,
}

public enum TrustProfile { Production, Development }
