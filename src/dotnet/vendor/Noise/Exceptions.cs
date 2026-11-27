// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: none apart from this header.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

using System.Security.Cryptography;

namespace Noise;

	internal static class Exceptions
	{
		public static void ThrowIfNull(object value, string name)
		{
			if (value == null)
			{
				throw new ArgumentNullException(name);
			}
		}

		public static void ThrowIfDisposed(bool disposed, string name)
		{
			ObjectDisposedException.ThrowIf(disposed, name);
		}

		public static void ThrowIfFailure(int result, string operation)
		{
			if (result != 0)
			{
				throw new CryptographicException($"libsodium operation failed: {operation}.");
			}
		}
	}
