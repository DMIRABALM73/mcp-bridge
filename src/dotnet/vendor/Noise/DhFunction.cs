// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: modernized only, as listed on the next line.
// Modernized (NM-01, NM-02, NM-03): why, where, how and the original code are in ../MODERNIZATION.md.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

namespace Noise;

/// <summary>
/// Constants representing the available DH functions.
/// </summary>
public sealed class DhFunction
{
	/// <summary>
	/// The Curve25519 DH function (aka "X25519" in
	/// <see href="https://tools.ietf.org/html/rfc7748">RFC 7748</see>).
	/// </summary>
	public static readonly DhFunction Curve25519 = new("25519");

	private readonly string name;

	private DhFunction(string name) => this.name = name;

	/// <summary>
	/// Returns a string that represents the current object.
	/// </summary>
	/// <returns>The name of the current DH function.</returns>
	public override string ToString() => name;

	internal static DhFunction Parse(ReadOnlySpan<char> s)
	{
		return s switch
		{
			var _ when s.SequenceEqual(Curve25519.name.AsSpan()) => Curve25519,
			_ => throw new ArgumentException("Unknown DH function.", nameof(s)),
		};
	}
}
