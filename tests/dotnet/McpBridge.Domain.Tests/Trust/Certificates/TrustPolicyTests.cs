using McpBridge.Domain.Trust.Certificates;

namespace McpBridge.Domain.Tests.Trust.Certificates;

// TODO(SEC-01): add tests for NotBefore on both sides of the allowed clock skew.
// TODO(SEC-03): add a weak key case for next-pin rotation.
public class TrustPolicyTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);
    private static readonly CertificatePin PinA = CertificatePin.FromSha256(new byte[32]);
    private static readonly CertificatePin PinB = CertificatePin.FromSha256(Enumerable.Repeat((byte)1, 32).ToArray());

    private static CertificateFacts Facts(RootKind root = RootKind.DeploymentCa, int days = 7, KeyAlgorithm alg = KeyAlgorithm.Ed25519, int bits = 256, bool revoked = false, CertificatePin? pin = null) =>
        new(pin ?? PinA, root, true, Now.AddDays(-1), Now.AddDays(days), alg, bits, revoked, "site-prod", "home");

    private static TrustDecision Rate(CertificateFacts f, CertificatePin? current = null, CertificatePin? next = null) =>
        TrustPolicy.Evaluate(f, "site-prod", "home", current, next, Now);

    [Fact] public void PrivateCaIsAccepted() => Assert.Equal(TrustLevel.PrivateCa, Rate(Facts(days: 30)).Level);

    [Fact] public void PublicCaIsCaTrusted() => Assert.Equal(TrustLevel.CaTrusted, Rate(Facts(RootKind.OsOrConfiguredStore, 30)).Level);

    [Fact] public void SelfSignedIsWarn() => Assert.Contains(TrustReason.SelfSigned, Rate(Facts(RootKind.SelfSigned, 30)).Reasons);

    [Fact] public void ExpiringSoonIsWarn() => Assert.Equal(TrustLevel.Warn, Rate(Facts(days: 7)).Level);

    [Fact] public void WeakRsaIsWarn() => Assert.Contains(TrustReason.WeakKey, Rate(Facts(days: 30, alg: KeyAlgorithm.Rsa, bits: 2048)).Reasons);

    [Fact] public void RevokedIsReject() => Assert.Equal(TrustLevel.Reject, Rate(Facts(revoked: true)).Level);

    [Fact] public void PinnedMatchIsPinned() => Assert.Equal(TrustLevel.Pinned, Rate(Facts(days: 30), current: PinA).Level);

    [Fact] public void PinChangeWithoutNoticeIsReject() =>
        Assert.Contains(TrustReason.PinChangedWithoutNotice, Rate(Facts(days: 30, pin: PinB), current: PinA).Reasons);

    [Fact] public void SignedRotationIsAccepted() =>
        Assert.Equal(TrustLevel.Pinned, Rate(Facts(days: 30, pin: PinB), current: PinA, next: PinB).Level);
}
