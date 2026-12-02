// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: a failed libsodium call now throws, marked below. Upstream ignored the result.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).
// Modernized (NM-01, NM-02, NM-04): why, where, how and the original code are in ../MODERNIZATION.md.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Noise;

/// <summary>
/// BLAKE2b from <see href="https://tools.ietf.org/html/rfc7693">RFC 7693</see>
/// with digest length 64.
/// </summary>
internal sealed class Blake2b : IHash
{
	private readonly IntPtr raw;
	private readonly IntPtr aligned;
	private bool disposed;

	public Blake2b()
	{
		// The crypto_generichash_state structure is packed and its length is
		// either 357 or 361 bytes. For this reason, padding must be added in
		// order to ensure proper alignment.

		int size = 361;
		int alignment = 64;

		raw = Marshal.AllocHGlobal(size + alignment - 1);
		aligned = Utilities.Align(raw, alignment);

		Reset();
	}

	public int HashLen => 64;
	public int BlockLen => 128;

	public void AppendData(ReadOnlySpan<byte> data)
	{
		if (!data.IsEmpty)
		{
			// Changed from upstream: a failure throws. Upstream ignored the result.
			Exceptions.ThrowIfFailure(Libsodium.crypto_generichash_blake2b_update(
				aligned,
				ref MemoryMarshal.GetReference(data),
				(ulong)data.Length
			), "crypto_generichash_blake2b_update");
		}
	}

	public void GetHashAndReset(Span<byte> hash)
	{
		Debug.Assert(hash.Length == HashLen);

		// Changed from upstream: a failure throws. Upstream ignored the result.
		Exceptions.ThrowIfFailure(Libsodium.crypto_generichash_blake2b_final(
			aligned,
			ref MemoryMarshal.GetReference(hash),
			(UIntPtr)hash.Length
		), "crypto_generichash_blake2b_final");

		Reset();
	}

	private void Reset()
	{
		// Changed from upstream: a failure throws. Upstream ignored the result.
		Exceptions.ThrowIfFailure(Libsodium.crypto_generichash_blake2b_init(aligned, null, UIntPtr.Zero, (UIntPtr)HashLen), "crypto_generichash_blake2b_init");
	}

	public void Dispose()
	{
		if (!disposed)
		{
			Marshal.FreeHGlobal(raw);
			disposed = true;
		}
	}
}
