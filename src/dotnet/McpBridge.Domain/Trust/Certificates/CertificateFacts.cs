// TODO(L-13): one top-level type per file (decision D-2).
namespace McpBridge.Domain.Trust.Certificates;

public enum RootKind { None, SelfSigned, OsOrConfiguredStore, DeploymentCa, Unknown }

public enum KeyAlgorithm { Ed25519, EcdsaP256, Rsa, Other }

/// <summary>Plain facts about a presented certificate, filled by Infrastructure; the domain decides.</summary>
public sealed record CertificateFacts(
    CertificatePin Pin,
    RootKind Root,
    bool ChainValid,
    DateTimeOffset NotBefore,
    DateTimeOffset NotAfter,
    KeyAlgorithm Algorithm,
    int KeySizeBits,
    bool Revoked,
    string DeploymentIdInSan,
    string NodeIdInSan);

public sealed record TrustDecision(TrustLevel Level, IReadOnlyList<TrustReason> Reasons)
{
    public bool Accepts => Level is TrustLevel.Pinned or TrustLevel.CaTrusted or TrustLevel.PrivateCa;
}
