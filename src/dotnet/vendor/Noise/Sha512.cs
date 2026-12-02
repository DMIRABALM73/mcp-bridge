// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: a failed libsodium call now throws, marked below. Upstream ignored the result.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).
// Modernized (NM-01, NM-02, NM-04): why, where, how and the original code are in ../MODERNIZATION.md.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Noise;

/// <summary>
/// SHA-512 from <see href="https://nvlpubs.nist.gov/nistpubs/FIPS/NIST.FIPS.180-4.pdf">FIPS 180-4</see>.
/// </summary>
internal sealed class Sha512 : IHash
{
	// typedef struct crypto_hash_sha512_state {
	//     uint64_t state[8];
	//     uint64_t count[2];
	//     uint8_t  buf[128];
	// } crypto_hash_sha512_state;

	private readonly IntPtr state = Marshal.AllocHGlobal(208);
	private bool disposed;

	public Sha512() => Reset();

	public int HashLen => 64;
	public int BlockLen => 128;

	public void AppendData(ReadOnlySpan<byte> data)
	{
		if (!data.IsEmpty)
		{
			// Changed from upstream: a failure throws. Upstream ignored the result.
			Exceptions.ThrowIfFailure(Libsodium.crypto_hash_sha512_update(
				state,
				ref MemoryMarshal.GetReference(data),
				(ulong)data.Length
			), "crypto_hash_sha512_update");
		}
	}

	public void GetHashAndReset(Span<byte> hash)
	{
		Debug.Assert(hash.Length == HashLen);

		// Changed from upstream: a failure throws. Upstream ignored the result.
		Exceptions.ThrowIfFailure(Libsodium.crypto_hash_sha512_final(
			state,
			ref MemoryMarshal.GetReference(hash)
		), "crypto_hash_sha512_final");

		Reset();
	}

	private void Reset()
	{
		// Changed from upstream: a failure throws. Upstream ignored the result.
		Exceptions.ThrowIfFailure(Libsodium.crypto_hash_sha512_init(state), "crypto_hash_sha512_init");
	}

	public void Dispose()
	{
		if (!disposed)
		{
			Marshal.FreeHGlobal(state);
			disposed = true;
		}
	}
}
