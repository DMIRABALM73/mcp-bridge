using System.Security.Cryptography;

namespace McpBridge.Domain.Trust.Certificates;

/// <summary>SHA-256 of the certificate's SubjectPublicKeyInfo (32 bytes).</summary>
public sealed class CertificatePin : IEquatable<CertificatePin>
{
    private readonly byte[] _hash;

    private CertificatePin(byte[] hash) => _hash = hash;

    public static CertificatePin FromSha256(ReadOnlySpan<byte> hash) =>
        hash.Length == 32 ? new CertificatePin(hash.ToArray()) : throw new ArgumentException("A pin is 32 bytes.", nameof(hash));

    // TODO(C-15): use the Convert.FromHexString overload that returns OperationStatus instead of catching FormatException.
    public static CertificatePin? TryParseHex(string text)
    {
        var hex = text.Replace(" ", "", StringComparison.Ordinal).Replace(":", "", StringComparison.Ordinal);
        try
        {
            var bytes = Convert.FromHexString(hex);
            return bytes.Length == 32 ? new CertificatePin(bytes) : null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    public ReadOnlySpan<byte> Hash => _hash;

    /// <summary>Constant-time comparison.</summary>
    public bool Matches(CertificatePin other) => CryptographicOperations.FixedTimeEquals(_hash, other._hash);

    public bool Equals(CertificatePin? other) => other is not null && Matches(other);

    public override bool Equals(object? obj) => obj is CertificatePin other && Equals(other);

    public override int GetHashCode() => BitConverter.ToInt32(_hash, 0);

    /// <summary>64 hex characters in groups of 4, for typing out of band.</summary>
    public override string ToString() =>
        string.Join(' ', Enumerable.Range(0, 16).Select(i => Convert.ToHexString(_hash, i * 2, 2)));
}
