// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: modernized only, as listed on the next line.
// Modernized (NM-01): why, where, how and the original code are in ../MODERNIZATION.md.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

namespace Noise.Tests;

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
