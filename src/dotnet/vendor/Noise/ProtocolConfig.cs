// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: modernized only, as listed on the next line.
// Modernized (NM-01, NM-02, NM-08): why, where, how and the original code are in ../MODERNIZATION.md.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

namespace Noise;

// Modernized (NM-08): the properties were `{ get; set; }`. They are now set only while the object is built.
/// <summary>
/// A set of parameters used to instantiate an initial
/// <see cref="IHandshakeState"/> from a concrete <see cref="Protocol"/>.
/// </summary>
public sealed class ProtocolConfig
{
	/// <summary>
	/// Initializes a new instance of the <see cref="ProtocolConfig"/> class.
	/// </summary>
	/// <param name="initiator">A boolean indicating the initiator or responder role.</param>
	/// <param name="prologue">
	/// A byte sequence which may be zero-length, or which may contain
	/// context information that both parties want to confirm is identical.
	/// </param>
	/// <param name="s">The local static private key.</param>
	/// <param name="rs">The remote party's static public key.</param>
	/// <param name="psks">The collection of zero or more 32-byte pre-shared secret keys.</param>
	public ProtocolConfig(
		bool initiator = default,
		byte[] prologue = default,
		byte[] s = default,
		byte[] rs = default,
		IEnumerable<byte[]> psks = default)
	{
		Initiator = initiator;
		Prologue = prologue;
		LocalStatic = s;
		RemoteStatic = rs;
		PreSharedKeys = psks;
	}

	/// <summary>
	/// Gets or sets the initiator or responder role.
	/// </summary>
	public bool Initiator { get; init; }

	/// <summary>
	/// Gets or sets the prologue (a byte sequence which may be
	/// zero-length, or which may contain context information
	/// that both parties want to confirm is identical).
	/// </summary>
	public byte[] Prologue { get; init; }

	/// <summary>
	/// Gets or sets the local static private key.
	/// </summary>
	public byte[] LocalStatic { get; init; }

	/// <summary>
	/// Gets or sets the remote party's static public key.
	/// </summary>
	public byte[] RemoteStatic { get; init; }

	/// <summary>
	/// Gets or sets the collection of zero or more 32-byte pre-shared secret keys.
	/// </summary>
	public IEnumerable<byte[]> PreSharedKeys { get; init; }
}
