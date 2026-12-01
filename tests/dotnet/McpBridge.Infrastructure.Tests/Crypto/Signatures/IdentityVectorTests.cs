using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using NSec.Cryptography;

namespace McpBridge.Infrastructure.Tests.Crypto.Signatures;

/// <summary>
/// FR-001-23, FR-001-25, FR-001-29: the shared identity vectors themselves. Each accept vector verifies with the
/// platform library set as the protocol says. Each reject vector is shown to fail for the reason it names, so that
/// it is not merely a damaged signature.
/// </summary>
public class IdentityVectorTests
{
    private static readonly string[] SignatureFiles = ["identity-ed25519.json", "identity-ecdsa.json", "identity-rsa.json"];
    private static readonly string[] Legs = ["hop", "e2e"];
    private static readonly string[] Roles = ["initiator", "responder"];
    private static readonly string[] Factors = ["cert", "apikey"];

    // The platform accepts these although the protocol refuses them, so our own key rules must.
    private static readonly string[] KindsOnlyOurKeyRulesRefuse = ["exponent-1"];

    // Every encoding of a point of low order on edwards25519: the eight canonical ones, then those with a
    // y that is not reduced, or a zero x with its sign bit set.
    private static readonly string[] LowOrderEncodings =
    [
        "0100000000000000000000000000000000000000000000000000000000000000",
        "ecffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff7f",
        "0000000000000000000000000000000000000000000000000000000000000000",
        "0000000000000000000000000000000000000000000000000000000000000080",
        "26e8958fc2b227b045c3f489f2ef98f0d5dfac05d3c63339b13802886d53fc05",
        "26e8958fc2b227b045c3f489f2ef98f0d5dfac05d3c63339b13802886d53fc85",
        "c7176a703d4dd84fba3c0b760d10670f2a2053fa2c39ccc64ec7fd7792ac037a",
        "c7176a703d4dd84fba3c0b760d10670f2a2053fa2c39ccc64ec7fd7792ac03fa",
        "0100000000000000000000000000000000000000000000000000000000000080",
        "ecffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff",
        "edffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff7f",
        "edffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff",
        "eeffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff7f",
        "eeffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff",
    ];

    private static readonly BigInteger Ed25519Order =
        BigInteger.Pow(2, 252) + BigInteger.Parse("27742317777372353535851937790883648493", System.Globalization.CultureInfo.InvariantCulture);

    public static TheoryData<string, string> Signatures()
    {
        var data = new TheoryData<string, string>();
        foreach (var file in SignatureFiles)
        {
            foreach (var name in Load(file).Select(v => v.Name))
            {
                data.Add(file, name);
            }
        }

        return data;
    }

    [Fact]
    public void SignedInputsAreTheEightLabelsFollowedByTheHandshakeHash()
    {
        using var document = Read("identity-signed-input.json");
        var hash = Convert.FromHexString(document.RootElement.GetProperty("handshake_hash_hex").GetString()!);
        var vectors = document.RootElement.GetProperty("vectors").EnumerateArray().ToList();
        var expected = from leg in Legs
                       from role in Roles
                       from factor in Factors
                       select $"mcpbridge/v1/{leg}/{role}/{factor}";

        Assert.Equal(32, hash.Length);
        Assert.Equal(expected.Order(StringComparer.Ordinal), vectors.Select(v => Text(v, "label")).Order(StringComparer.Ordinal));
        foreach (var vector in vectors)
        {
            var label = Text(vector, "label");
            Assert.Equal($"mcpbridge/v1/{Text(vector, "leg")}/{Text(vector, "role")}/{Text(vector, "factor")}", label);
            Assert.Equal(Convert.ToHexStringLower([.. Encoding.ASCII.GetBytes(label), .. hash]), Text(vector, "input_hex"));
            Assert.DoesNotContain(vectors, other => Text(other, "label") != label && Text(other, "label").StartsWith(label, StringComparison.Ordinal));
        }
    }

    [Theory]
    [MemberData(nameof(Signatures))]
    public void ThePlatformVerdictMatchesTheVector(string file, string name)
    {
        var vector = Load(file).Single(v => v.Name == name);

        var accepted = Verify(vector, vector.Message, vector.Signature);

        var shouldPass = vector.Expected == "accept" || KindsOnlyOurKeyRulesRefuse.Contains(vector.Kind);
        Assert.True(accepted == shouldPass, $"{name}: the platform {(accepted ? "accepted" : "refused")} it");
    }

    [Theory]
    [MemberData(nameof(Signatures))]
    public void EachRejectVectorFailsForTheReasonItNames(string file, string name)
    {
        var all = Load(file);
        var vector = all.Single(v => v.Name == name);
        if (vector.Expected == "accept")
        {
            Assert.Equal("valid", vector.Kind);
            return;
        }

        // The accepted signature made with the same key over the same input, where there is one.
        var twin = all.FirstOrDefault(v => v.Expected == "accept" && v.PublicKey.SequenceEqual(vector.PublicKey) && v.Message.SequenceEqual(vector.Message));
        switch (vector.Kind)
        {
            case "other-role-label" or "other-factor-label" or "other-leg-label" or "other-handshake-hash" or "changed-message":
                Assert.NotEqual(vector.Message, vector.SignedMessage!);
                Assert.True(Verify(vector, vector.SignedMessage!, vector.Signature), $"{name}: not a genuine signature");
                break;
            case "changed-signature":
                Assert.Equal(1, twin!.Signature.Zip(vector.Signature).Sum(pair => BitOperations.PopCount((uint)(pair.First ^ pair.Second))));
                break;
            case "other-key":
                Assert.Contains(all, v => v.Expected == "accept" && v.Signature.SequenceEqual(vector.Signature) && !v.PublicKey.SequenceEqual(vector.PublicKey));
                break;
            case "wrong-length":
                Assert.NotEqual(twin!.Signature.Length, vector.Signature.Length);
                var shared = Math.Min(twin.Signature.Length, vector.Signature.Length);
                Assert.Equal(twin.Signature[..shared], vector.Signature[..shared]);
                break;
            case "unreduced-s":
                Assert.Equal(twin!.Signature[..32], vector.Signature[..32]);
                Assert.Equal(
                    new BigInteger(twin.Signature.AsSpan(32), isUnsigned: true) + Ed25519Order,
                    new BigInteger(vector.Signature.AsSpan(32), isUnsigned: true));
                break;
            // The three Ed25519 kinds below each isolate one rule. That their signatures satisfy a looser check
            // needs point arithmetic, which this test does not have (testvectors/noise/README.md).
            case "low-order-key":
                Assert.True(IsLowOrder(KeyBytes(vector)) && !IsLowOrder(vector.Signature[..32]) && HasReducedS(vector.Signature));
                break;
            case "low-order-r":
                Assert.True(!IsLowOrder(KeyBytes(vector)) && IsLowOrder(vector.Signature[..32]) && HasReducedS(vector.Signature));
                break;
            case "needs-the-cofactor":
                Assert.True(!IsLowOrder(KeyBytes(vector)) && !IsLowOrder(vector.Signature[..32]) && HasReducedS(vector.Signature));
                break;
            case "der-encoding":
                using (var key = EcdsaKey(vector.PublicKey))
                {
                    Assert.True(key.VerifyData(vector.Message, vector.Signature, HashOf(vector.Scheme), DSASignatureFormat.Rfc3279DerSequence));
                }

                break;
            case "zero-signature":
                Assert.All(vector.Signature, b => Assert.Equal(0, b));
                Assert.Equal(twin!.Signature.Length, vector.Signature.Length);
                break;
            case "s-equals-order":
                var half = twin!.Signature.Length / 2;
                Assert.Equal(twin.Signature[..half], vector.Signature[..half]);
                using (var key = EcdsaKey(vector.PublicKey))
                {
                    var order = new BigInteger(key.ExportExplicitParameters(false).Curve.Order, isUnsigned: true, isBigEndian: true);
                    Assert.Equal(order, new BigInteger(vector.Signature.AsSpan(half), isUnsigned: true, isBigEndian: true));
                }

                break;
            case "other-hash" when vector.Scheme.StartsWith("ecdsa", StringComparison.Ordinal):
                using (var key = EcdsaKey(vector.PublicKey))
                {
                    Assert.True(key.VerifyData(vector.Message, vector.Signature, new HashAlgorithmName(vector.SignedHash!), DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
                }

                break;
            case "other-hash":
                using (var key = RsaKey(vector.PublicKey))
                {
                    var encoded = EncodedMessage(key, vector.Signature);
                    Assert.Equal(32, PssSaltLength(encoded, key.KeySize, new HashAlgorithmName(vector.SignedHash!)));
                }

                break;
            case "other-salt-length":
                using (var key = RsaKey(vector.PublicKey))
                {
                    Assert.NotEqual(32, vector.SaltLength!.Value);
                    Assert.Equal(vector.SaltLength.Value, PssSaltLength(EncodedMessage(key, vector.Signature), key.KeySize, HashAlgorithmName.SHA256));
                }

                break;
            case "pkcs1-v15":
                using (var key = RsaKey(vector.PublicKey))
                {
                    Assert.True(key.VerifyData(vector.Message, vector.Signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
                }

                break;
            case "exponent-1":
                using (var key = RsaKey(vector.PublicKey))
                {
                    Assert.Equal([1], key.ExportParameters(false).Exponent!);
                }

                break;
            default:
                Assert.Fail($"{name}: no check for kind {vector.Kind}");
                break;
        }
    }

    [Fact]
    public void EverySchemeHasAcceptAndRejectVectorsAndTheRequiredCases()
    {
        var all = SignatureFiles.SelectMany(Load).ToList();
        string[] schemes = ["ed25519", "ecdsa-p256-sha256", "ecdsa-p384-sha384", "ecdsa-p521-sha512", "rsa-pss-sha256"];

        Assert.Equal(all.Count, all.Select(v => v.Name).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(schemes.Order(StringComparer.Ordinal), all.Select(v => v.Scheme).Distinct().Order(StringComparer.Ordinal));
        foreach (var scheme in schemes)
        {
            Assert.Contains(all, v => v.Scheme == scheme && v.Expected == "accept");
            Assert.Contains(all, v => v.Scheme == scheme && v.Kind == "other-role-label");
            Assert.Contains(all, v => v.Scheme == scheme && v.Kind == "changed-signature");
        }

        string[] required = ["other-factor-label", "other-leg-label", "other-handshake-hash", "der-encoding", "pkcs1-v15", "low-order-key", "low-order-r", "needs-the-cofactor", "exponent-1"];
        Assert.All(required, kind => Assert.Contains(all, v => v.Kind == kind));
        Assert.Equal(
            LowOrderEncodings.Order(StringComparer.Ordinal),
            all.Where(v => v.Kind == "low-order-key").Select(v => Convert.ToHexStringLower(KeyBytes(v))).Order(StringComparer.Ordinal));
        Assert.Equal(2, all.Count(v => v.Kind == "needs-the-cofactor"));
    }

    private static byte[] KeyBytes(Vector vector) => vector.PublicKey[^32..];

    private static bool IsLowOrder(byte[] encoding) => LowOrderEncodings.Contains(Convert.ToHexStringLower(encoding));

    private static bool HasReducedS(byte[] signature)
    {
        var s = new BigInteger(signature.AsSpan(32), isUnsigned: true);
        return s > BigInteger.Zero && s < Ed25519Order;
    }

    private static bool Verify(Vector vector, byte[] message, byte[] signature)
    {
        if (vector.Scheme == "ed25519")
        {
            return PublicKey.TryImport(SignatureAlgorithm.Ed25519, vector.PublicKey, KeyBlobFormat.PkixPublicKey, out var key)
                && SignatureAlgorithm.Ed25519.Verify(key!, message, signature);
        }

        if (vector.Scheme == "rsa-pss-sha256")
        {
            using var rsa = RsaKey(vector.PublicKey);
            return rsa.VerifyData(message, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
        }

        using var ecdsa = EcdsaKey(vector.PublicKey);
        return ecdsa.VerifyData(message, signature, HashOf(vector.Scheme), DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
    }

    private static HashAlgorithmName HashOf(string scheme) => scheme switch
    {
        "ecdsa-p256-sha256" => HashAlgorithmName.SHA256,
        "ecdsa-p384-sha384" => HashAlgorithmName.SHA384,
        "ecdsa-p521-sha512" => HashAlgorithmName.SHA512,
        _ => throw new ArgumentOutOfRangeException(nameof(scheme), scheme, null),
    };

    private static ECDsa EcdsaKey(byte[] spki)
    {
        var key = ECDsa.Create();
        key.ImportSubjectPublicKeyInfo(spki, out _);
        return key;
    }

    private static RSA RsaKey(byte[] spki)
    {
        var key = RSA.Create();
        key.ImportSubjectPublicKeyInfo(spki, out _);
        return key;
    }

    // The signature raised to the public exponent: the PSS encoded message.
    private static byte[] EncodedMessage(RSA key, byte[] signature)
    {
        var parameters = key.ExportParameters(false);
        var value = BigInteger.ModPow(
            new BigInteger(signature, isUnsigned: true, isBigEndian: true),
            new BigInteger(parameters.Exponent, isUnsigned: true, isBigEndian: true),
            new BigInteger(parameters.Modulus, isUnsigned: true, isBigEndian: true));
        var bytes = value.ToByteArray(isUnsigned: true, isBigEndian: true);
        var length = (key.KeySize - 1 + 7) / 8;
        return [.. new byte[length - bytes.Length], .. bytes];
    }

    // Unmasks an EMSA-PSS encoded message (RFC 8017, 9.1.2) and returns the length of the salt it carries.
    private static int PssSaltLength(byte[] encoded, int modulusBits, HashAlgorithmName hash)
    {
        var hashLength = hash == HashAlgorithmName.SHA384 ? 48 : 32;
        Assert.Equal(0xbc, encoded[^1]);
        var digest = encoded[^(hashLength + 1)..^1];
        var block = encoded[..^(hashLength + 1)];
        var mask = new List<byte>();
        for (var counter = 0; mask.Count < block.Length; counter++)
        {
            byte[] index = [(byte)(counter >> 24), (byte)(counter >> 16), (byte)(counter >> 8), (byte)counter];
            mask.AddRange(CryptographicOperations.HashData(hash, [.. digest, .. index]));
        }

        for (var i = 0; i < block.Length; i++)
        {
            block[i] ^= mask[i];
        }

        block[0] &= (byte)(0xff >> ((8 * encoded.Length) - (modulusBits - 1)));
        var separator = Array.FindIndex(block, b => b != 0);
        Assert.Equal(1, block[separator]);
        return block.Length - separator - 1;
    }

    private static JsonDocument Read(string file) =>
        JsonDocument.Parse(File.ReadAllText(Repository.PathTo(Path.Combine("testvectors", "noise", file))));

    private static List<Vector> Load(string file)
    {
        using var document = Read(file);
        return [.. document.RootElement.GetProperty("vectors").EnumerateArray().Select(v => new Vector(
            Text(v, "name"),
            Text(v, "scheme"),
            Text(v, "kind"),
            Text(v, "expected"),
            Convert.FromHexString(Text(v, "public_key_spki_hex")),
            Convert.FromHexString(Text(v, "message_hex")),
            Convert.FromHexString(Text(v, "signature_hex")),
            v.TryGetProperty("signed_message_hex", out var signed) ? Convert.FromHexString(signed.GetString()!) : null,
            v.TryGetProperty("signed_hash", out var signedHash) ? signedHash.GetString() : null,
            v.TryGetProperty("salt_length", out var salt) ? salt.GetInt32() : null))];
    }

    private static string Text(JsonElement element, string name) => element.GetProperty(name).GetString()!;

    private sealed record Vector(
        string Name,
        string Scheme,
        string Kind,
        string Expected,
        byte[] PublicKey,
        byte[] Message,
        byte[] Signature,
        byte[]? SignedMessage,
        string? SignedHash,
        int? SaltLength);
}
