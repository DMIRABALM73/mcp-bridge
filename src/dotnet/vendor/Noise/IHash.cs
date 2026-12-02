// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: modernized only, as listed on the next line.
// Modernized (NM-01, NM-02, NM-03, NM-04, NM-06): why, where, how and the original code are in ../MODERNIZATION.md.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

namespace Noise;

// Modernized (NM-04, NM-06): was `interface Hash` in Hash.cs. .NET interface names start with I.
/// <summary>
/// Hash functions (and associated constants).
/// </summary>
internal interface IHash : IDisposable
{
	/// <summary>
	/// A constant specifying the size in bytes of the hash output.
	/// </summary>
	public int HashLen { get; }

	/// <summary>
	/// A constant specifying the size in bytes that the hash function
	/// uses internally to divide its input for iterative processing.
	/// </summary>
	public int BlockLen { get; }

	/// <summary>
	/// Appends the specified data to the data already processed in the hash.
	/// </summary>
	public void AppendData(ReadOnlySpan<byte> data);

	/// <summary>
	/// Retrieves the hash for the accumulated data into the hash parameter,
	/// and resets the object to its initial state.
	/// </summary>
	public void GetHashAndReset(Span<byte> hash);
}
