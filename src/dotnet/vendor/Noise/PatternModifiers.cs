// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: modernized only, as listed on the next line.
// Modernized (NM-01, NM-02): why, where, how and the original code are in ../MODERNIZATION.md.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

namespace Noise;

/// <summary>
/// Pattern modifiers specify arbitrary extensions or modifications
/// to the behavior specified by the handshake pattern.
/// </summary>
[Flags]
public enum PatternModifiers
{
	/// <summary>
	/// No pattern modifiers were selected.
	/// </summary>
	None = 0,

	/// <summary>
	/// The fallback modifier converts an Alice-initiated pattern to
	/// a Bob-initiated pattern by converting Alice's initial message
	/// to a pre-message that Bob must receive through some other
	/// means (e.g. as the initial field in an initial IK message from
	/// Alice). After this conversion, the rest of the handshake
	/// pattern is interpreted as a Bob-initiated handshake pattern.
	/// </summary>
	Fallback = 1,

	/// <summary>
	/// The modifier psk0 places a "psk" token at
	/// the beginning of the first handshake message.
	/// </summary>
	Psk0 = 2,

	/// <summary>
	/// The modifier psk1 places a "psk" token at
	/// the end of the first handshake message.
	/// </summary>
	Psk1 = 4,

	/// <summary>
	/// The modifier psk2 places a "psk" token at
	/// the end of the second handshake message.
	/// </summary>
	Psk2 = 8,

	/// <summary>
	/// The modifier psk0 places a "psk" token at
	/// the end of the third handshake message.
	/// </summary>
	Psk3 = 16
}
