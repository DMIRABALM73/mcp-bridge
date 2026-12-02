// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: modernized only, as listed on the next line.
// Modernized (NM-01, NM-02, NM-03, NM-04, NM-05): why, where, how and the original code are in ../MODERNIZATION.md.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

using System.Diagnostics;

namespace Noise;

/// <summary>
/// HMAC-based Extract-and-Expand Key Derivation Function, defined in
/// <see href="https://tools.ietf.org/html/rfc5869">RFC 5869</see>.
/// </summary>
internal sealed class Hkdf<THash> : IDisposable where THash : IHash, new()
{
	private static readonly byte[] one = [1];
	private static readonly byte[] two = [2];
	private static readonly byte[] three = [3];

	private readonly THash inner = new();
	private readonly THash outer = new();
	private bool disposed;

	/// <summary>
	/// Takes a chainingKey byte sequence of length HashLen,
	/// and an inputKeyMaterial byte sequence with length
	/// either zero bytes, 32 bytes, or DhLen bytes. Writes a
	/// byte sequences of length 2 * HashLen into output parameter.
	/// </summary>
	public void ExtractAndExpand2(
		ReadOnlySpan<byte> chainingKey,
		ReadOnlySpan<byte> inputKeyMaterial,
		Span<byte> output)
	{
		int hashLen = inner.HashLen;

		Debug.Assert(chainingKey.Length == hashLen);
		Debug.Assert(output.Length == 2 * hashLen);

		Span<byte> tempKey = stackalloc byte[hashLen];
		HmacHash(chainingKey, tempKey, inputKeyMaterial);

		var output1 = output[..hashLen];
		HmacHash(tempKey, output1, one);

		var output2 = output.Slice(hashLen, hashLen);
		HmacHash(tempKey, output2, output1, two);
	}

	/// <summary>
	/// Takes a chainingKey byte sequence of length HashLen,
	/// and an inputKeyMaterial byte sequence with length
	/// either zero bytes, 32 bytes, or DhLen bytes. Writes a
	/// byte sequences of length 3 * HashLen into output parameter.
	/// </summary>
	public void ExtractAndExpand3(
		ReadOnlySpan<byte> chainingKey,
		ReadOnlySpan<byte> inputKeyMaterial,
		Span<byte> output)
	{
		int hashLen = inner.HashLen;

		Debug.Assert(chainingKey.Length == hashLen);
		Debug.Assert(output.Length == 3 * hashLen);

		Span<byte> tempKey = stackalloc byte[hashLen];
		HmacHash(chainingKey, tempKey, inputKeyMaterial);

		var output1 = output[..hashLen];
		HmacHash(tempKey, output1, one);

		var output2 = output.Slice(hashLen, hashLen);
		HmacHash(tempKey, output2, output1, two);

		var output3 = output.Slice(2 * hashLen, hashLen);
		HmacHash(tempKey, output3, output2, three);
	}

	private void HmacHash(
		ReadOnlySpan<byte> key,
		Span<byte> hmac,
		ReadOnlySpan<byte> data1 = default,
		ReadOnlySpan<byte> data2 = default)
	{
		Debug.Assert(key.Length == inner.HashLen);
		Debug.Assert(hmac.Length == inner.HashLen);

		var blockLen = inner.BlockLen;

		Span<byte> ipad = stackalloc byte[blockLen];
		Span<byte> opad = stackalloc byte[blockLen];

		key.CopyTo(ipad);
		key.CopyTo(opad);

		for (int i = 0; i < blockLen; ++i)
		{
			ipad[i] ^= 0x36;
			opad[i] ^= 0x5C;
		}

		inner.AppendData(ipad);
		inner.AppendData(data1);
		inner.AppendData(data2);
		inner.GetHashAndReset(hmac);

		outer.AppendData(opad);
		outer.AppendData(hmac);
		outer.GetHashAndReset(hmac);
	}

	public void Dispose()
	{
		if (!disposed)
		{
			inner.Dispose();
			outer.Dispose();
			disposed = true;
		}
	}
}
