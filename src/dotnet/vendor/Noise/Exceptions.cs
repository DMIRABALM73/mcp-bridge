// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: ThrowIfFailure and the using it needs were added, marked below.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).
// Modernized (NM-01, NM-02, NM-11): why, where, how and the original code are in ../MODERNIZATION.md.

using System.Security.Cryptography; // Changed from upstream: for ThrowIfFailure.

namespace Noise;

internal static class Exceptions
{
	public static void ThrowIfNull(object value, string name)
	{
		// Modernized (NM-11): was `if (value == null) throw new ArgumentNullException(name);`.
		ArgumentNullException.ThrowIfNull(value, name);
	}

	public static void ThrowIfDisposed(bool disposed, string name)
	{
		if (disposed)
		{
			throw new ObjectDisposedException(name);
		}
	}

	// Changed from upstream: added. libsodium returns 0 on success.
	public static void ThrowIfFailure(int result, string function)
	{
		if (result != 0)
		{
			throw new CryptographicException($"libsodium call failed: {function}.");
		}
	}
}
