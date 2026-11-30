// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: a failed libsodium call now throws, marked below. Upstream ignored the result.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).
// Modernized (NM-01, NM-02, NM-04): why, where, how and the original code are in ../MODERNIZATION.md.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Noise;

/// <summary>
/// The Curve25519 DH function (aka "X25519" in
/// <see href="https://tools.ietf.org/html/rfc7748">RFC 7748</see>).
/// </summary>
internal sealed class Curve25519 : IDh
{
	public int DhLen => Libsodium.crypto_scalarmult_curve25519_SCALARBYTES;

	public KeyPair GenerateKeyPair()
	{
		var privateKey = Utilities.GetRandomBytes(DhLen);
		var publicKey = new byte[DhLen];

		// Changed from upstream: a failure throws. Upstream ignored the result.
		Exceptions.ThrowIfFailure(Libsodium.crypto_scalarmult_curve25519_base(publicKey, privateKey), "crypto_scalarmult_curve25519_base");

		return new KeyPair(privateKey, publicKey);
	}

	public KeyPair GenerateKeyPair(ReadOnlySpan<byte> privateKey)
	{
		Debug.Assert(privateKey.Length == DhLen);

		var privateKeyCopy = privateKey.ToArray();
		var publicKey = new byte[DhLen];

		// Changed from upstream: a failure throws. Upstream ignored the result.
		Exceptions.ThrowIfFailure(Libsodium.crypto_scalarmult_curve25519_base(publicKey, privateKeyCopy), "crypto_scalarmult_curve25519_base");

		return new KeyPair(privateKeyCopy, publicKey);
	}

	public void Dh(KeyPair keyPair, ReadOnlySpan<byte> publicKey, Span<byte> sharedKey)
	{
		Debug.Assert(keyPair.PrivateKey != null && keyPair.PrivateKey.Length == DhLen);
		Debug.Assert(publicKey.Length == DhLen);
		Debug.Assert(sharedKey.Length == DhLen);

		// Changed from upstream: a failure throws. Upstream ignored the result.
		Exceptions.ThrowIfFailure(Libsodium.crypto_scalarmult_curve25519(
			ref MemoryMarshal.GetReference(sharedKey),
			ref MemoryMarshal.GetReference(keyPair.PrivateKey.AsSpan()),
			ref MemoryMarshal.GetReference(publicKey)
		), "crypto_scalarmult_curve25519");
	}
}
