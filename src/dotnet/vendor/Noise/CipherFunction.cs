// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: modernized only, as listed on the next line.
// Modernized (NM-01, NM-02, NM-03): why, where, how and the original code are in ../MODERNIZATION.md.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

namespace Noise;

/// <summary>
/// Constants representing the available cipher functions.
/// </summary>
public sealed class CipherFunction
{
	/// <summary>
	/// AES256 with GCM from NIST Special Publication
	/// <see href="https://nvlpubs.nist.gov/nistpubs/Legacy/SP/nistspecialpublication800-38d.pdf">800-38D</see>.
	/// </summary>
	public static readonly CipherFunction AesGcm = new("AESGCM");

	/// <summary>
	/// AEAD_CHACHA20_POLY1305 from <see href="https://tools.ietf.org/html/rfc7539">RFC 7539</see>.
	/// </summary>
	public static readonly CipherFunction ChaChaPoly = new("ChaChaPoly");

	private readonly string name;

	private CipherFunction(string name) => this.name = name;

	/// <summary>
	/// Returns a string that represents the current object.
	/// </summary>
	/// <returns>The name of the current cipher function.</returns>
	public override string ToString() => name;

	internal static CipherFunction Parse(ReadOnlySpan<char> s)
	{
		return s switch
		{
			var _ when s.SequenceEqual(AesGcm.name.AsSpan()) => AesGcm,
			var _ when s.SequenceEqual(ChaChaPoly.name.AsSpan()) => ChaChaPoly,
			_ => throw new ArgumentException("Unknown cipher function.", nameof(s)),
		};
	}
}
