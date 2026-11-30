// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: a failed libsodium call now throws, marked below. Upstream ignored the result.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).
// Modernized (NM-01, NM-03, NM-04): why, where, how and the original code are in ../MODERNIZATION.md.

namespace Noise.Tests;

internal class FixedKeyDh : IDh
{
	private static readonly Curve25519 dh = new();
	private readonly byte[] privateKey;

	public FixedKeyDh()
	{
	}

	public FixedKeyDh(byte[] privateKey)
	{
		this.privateKey = privateKey;
	}

	public int DhLen => dh.DhLen;

	public KeyPair GenerateKeyPair()
	{
		var publicKey = new byte[DhLen];
		// Changed from upstream: a failure throws. Upstream ignored the result.
		Exceptions.ThrowIfFailure(Libsodium.crypto_scalarmult_curve25519_base(publicKey, privateKey), "crypto_scalarmult_curve25519_base");

		return new KeyPair(privateKey, publicKey);
	}

	public KeyPair GenerateKeyPair(ReadOnlySpan<byte> privateKey)
	{
		return dh.GenerateKeyPair(privateKey);
	}

	public void Dh(KeyPair keyPair, ReadOnlySpan<byte> publicKey, Span<byte> sharedKey)
	{
		dh.Dh(keyPair, publicKey, sharedKey);
	}
}
