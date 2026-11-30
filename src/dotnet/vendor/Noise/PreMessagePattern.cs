// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: modernized only, as listed on the next line.
// Modernized (NM-01, NM-02, NM-03): why, where, how and the original code are in ../MODERNIZATION.md.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

namespace Noise;

/// <summary>
/// A pre-message pattern is one of the following
/// sequences of tokens: "e", "s", "e, s", or empty.
/// </summary>
public sealed class PreMessagePattern
{
	/// <summary>
	/// The "e" pre-message pattern.
	/// </summary>
	public static readonly PreMessagePattern E = new(Token.E);

	/// <summary>
	/// The "s" pre-message pattern.
	/// </summary>
	public static readonly PreMessagePattern S = new(Token.S);

	/// <summary>
	/// The "e, s" pre-message pattern.
	/// </summary>
	public static readonly PreMessagePattern ES = new(Token.E, Token.S);

	/// <summary>
	/// The empty pre-message pattern.
	/// </summary>
	public static readonly PreMessagePattern Empty = new();

	private PreMessagePattern(params Token[] tokens)
	{
		Tokens = tokens;
	}

	/// <summary>
	/// Gets the tokens of the pre-message pattern.
	/// </summary>
	public IEnumerable<Token> Tokens { get; }
}
