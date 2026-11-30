// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: modernized only, as listed on the next line.
// Modernized (NM-01): why, where, how and the original code are in ../MODERNIZATION.md.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

namespace Noise;

/// <summary>
/// AEAD constants.
/// </summary>
internal static class Aead
{
	/// <summary>
	/// Secret key size in bytes.
	/// </summary>
	public const int KeySize = 32;

	/// <summary>
	/// Nonce size in bytes.
	/// </summary>
	public const int NonceSize = 12;

	/// <summary>
	/// Authentication tag size in bytes.
	/// </summary>
	public const int TagSize = 16;
}
