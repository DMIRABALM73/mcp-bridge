// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: modernized only, as listed on the next line.
// Modernized (NM-01, NM-02, NM-09, NM-10): why, where, how and the original code are in ../MODERNIZATION.md.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

using System.Diagnostics;
using System.Security.Cryptography;

namespace Noise;

/// <summary>
/// Various utility functions.
/// </summary>
internal static class Utilities
{
	/// <summary>
	/// Alignes the pointer up to the nearest alignment boundary.
	/// </summary>
	public static IntPtr Align(IntPtr ptr, int alignment)
	{
		ulong mask = (ulong)alignment - 1;
		return (IntPtr)(((ulong)ptr + mask) & ~mask);
	}

	/// <summary>
	/// Generates a cryptographically strong pseudorandom sequence of n bytes.
	/// </summary>
	public static byte[] GetRandomBytes(int n)
	{
		Debug.Assert(n > 0);

		var bytes = new byte[n];
		// Modernized (NM-10): was GetBytes on a static RandomNumberGenerator.Create() instance that was never disposed.
		RandomNumberGenerator.Fill(bytes);

		return bytes;
	}

	// Modernized (NM-09): was buffer.Clear() in a method marked NoInlining | NoOptimization, to stop the compiler removing it.
	// CryptographicOperations.ZeroMemory is the framework method that guarantees this.
	public static void ZeroMemory(Span<byte> buffer) => CryptographicOperations.ZeroMemory(buffer);
}
