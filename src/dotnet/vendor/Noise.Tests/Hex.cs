// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: none apart from this header.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

using System;

namespace Noise.Tests
{
	internal static class Hex
	{
		public static string Encode(byte[] raw)
		{
			return BitConverter.ToString(raw).Replace("-", String.Empty).ToLowerInvariant();
		}

		public static byte[] Decode(string hex)
		{
			byte[] raw = new byte[hex.Length / 2];

			for (int i = 0; i < raw.Length; ++i)
			{
				raw[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
			}

			return raw;
		}
	}
}
