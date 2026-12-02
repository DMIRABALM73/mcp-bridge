namespace McpBridge.Domain.Trust.Certificates;

// TODO(C-5): only static members; make the class static.
/// <summary>
/// Rates a certificate as PINNED, CA_TRUSTED, PRIVATE_CA, WARN or REJECT (spec 001, FR-001-03..05).
/// </summary>
public sealed class TrustPolicy
{
    public static readonly TimeSpan ExpiresSoonWindow = TimeSpan.FromDays(14);
    public static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(5);

    // TODO(SEC-01): NotBefore is never checked, so a certificate that is not yet valid is accepted.
    // TODO(C-27): long method; split reject reasons, warn reasons and pin rating.
    public static TrustDecision Evaluate(CertificateFacts facts, string expectedDeploymentId, string expectedNodeId, CertificatePin? currentPin, CertificatePin? nextPin, DateTimeOffset now)
    {
        var reject = new List<TrustReason>();
        if (facts.NotAfter < now - ClockSkew)
        {
            reject.Add(TrustReason.Expired);
        }

        if (facts.Revoked)
        {
            reject.Add(TrustReason.Revoked);
        }

        if (!string.Equals(facts.DeploymentIdInSan, expectedDeploymentId, StringComparison.Ordinal))
        {
            reject.Add(TrustReason.DeploymentMismatch);
        }

        if (expectedNodeId.Length > 0 && !string.Equals(facts.NodeIdInSan, expectedNodeId, StringComparison.Ordinal))
        {
            reject.Add(TrustReason.NodeIdMismatch);
        }

        if (currentPin is not null && !facts.Pin.Matches(currentPin) && (nextPin is null || !facts.Pin.Matches(nextPin)))
        {
            reject.Add(TrustReason.PinChangedWithoutNotice);
        }
        if (reject.Count > 0)
        {
            return new TrustDecision(TrustLevel.Reject, reject);
        }

        var warn = new List<TrustReason>();
        if (facts.Root == RootKind.SelfSigned)
        {
            warn.Add(TrustReason.SelfSigned);
        }

        if (facts.Root is RootKind.Unknown or RootKind.None || !facts.ChainValid)
        {
            warn.Add(TrustReason.UnknownCa);
        }

        // TODO(SEC-02): every certificate of 14 days or less rates WARN, even when pinned; FR-001-12 recommends 7 days or less.
        if (facts.NotAfter - now < ExpiresSoonWindow)
        {
            warn.Add(TrustReason.ExpiresSoon);
        }

        if (IsWeak(facts.Algorithm, facts.KeySizeBits))
        {
            warn.Add(TrustReason.WeakKey);
        }

        if (currentPin is not null && facts.Pin.Matches(currentPin))
        {
            return warn.Contains(TrustReason.WeakKey) || warn.Contains(TrustReason.ExpiresSoon)
                // TODO(C-10): use a collection expression (IDE0305).
                ? new TrustDecision(TrustLevel.Warn, warn.Where(r => r is TrustReason.WeakKey or TrustReason.ExpiresSoon).ToList())
                : new TrustDecision(TrustLevel.Pinned, []);
        }
        // TODO(SEC-03): rotation to the next pin skips the weak key and expiry warnings.
        if (nextPin is not null && facts.Pin.Matches(nextPin))
        {
            return new TrustDecision(TrustLevel.Pinned, [TrustReason.PinRotated]);
        }
        if (warn.Count > 0)
        {
            return new TrustDecision(TrustLevel.Warn, warn);
        }

        return facts.Root == RootKind.DeploymentCa
            ? new TrustDecision(TrustLevel.PrivateCa, [])
            : new TrustDecision(TrustLevel.CaTrusted, []);
    }

    /// <summary>Minimum key policy: Ed25519, ECDSA P-256, or RSA 3072.</summary>
    public static bool IsWeak(KeyAlgorithm algorithm, int keySizeBits) => algorithm switch
    {
        KeyAlgorithm.Ed25519 => false,
        KeyAlgorithm.EcdsaP256 => false,
        KeyAlgorithm.Rsa => keySizeBits < 3072,
        _ => true,
    };
}
