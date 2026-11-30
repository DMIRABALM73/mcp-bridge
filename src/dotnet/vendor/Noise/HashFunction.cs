// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: modernized only, as listed on the next line.
// Modernized (NM-01, NM-02, NM-03): why, where, how and the original code are in ../MODERNIZATION.md.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

namespace Noise;

/// <summary>
/// Constants representing the available hash functions.
/// </summary>
public sealed class HashFunction
{
	/// <summary>
	/// SHA-256 from <see href="https://nvlpubs.nist.gov/nistpubs/FIPS/NIST.FIPS.180-4.pdf">FIPS 180-4</see>.
	/// </summary>
	public static readonly HashFunction Sha256 = new("SHA256");

	/// <summary>
	/// SHA-512 from <see href="https://nvlpubs.nist.gov/nistpubs/FIPS/NIST.FIPS.180-4.pdf">FIPS 180-4</see>.
	/// </summary>
	public static readonly HashFunction Sha512 = new("SHA512");

	/// <summary>
	/// BLAKE2s from <see href="https://tools.ietf.org/html/rfc7693">RFC 7693</see>.
	/// </summary>
	public static readonly HashFunction Blake2s = new("BLAKE2s");

	/// <summary>
	/// BLAKE2b from <see href="https://tools.ietf.org/html/rfc7693">RFC 7693</see>.
	/// </summary>
	public static readonly HashFunction Blake2b = new("BLAKE2b");

	private readonly string name;

	private HashFunction(string name) => this.name = name;

	/// <summary>
	/// Returns a string that represents the current object.
	/// </summary>
	/// <returns>The name of the current hash function.</returns>
	public override string ToString() => name;

	internal static HashFunction Parse(ReadOnlySpan<char> s)
	{
		return s switch
		{
			var _ when s.SequenceEqual(Sha256.name.AsSpan()) => Sha256,
			var _ when s.SequenceEqual(Sha512.name.AsSpan()) => Sha512,
			var _ when s.SequenceEqual(Blake2s.name.AsSpan()) => Blake2s,
			var _ when s.SequenceEqual(Blake2b.name.AsSpan()) => Blake2b,
			_ => throw new ArgumentException("Unknown hash function.", nameof(s)),
		};
	}
}
