// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: modernized only, as listed on the next line.
// Modernized (NM-01, NM-02, NM-03, NM-04, NM-06): why, where, how and the original code are in ../MODERNIZATION.md.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

namespace Noise;

// Modernized (NM-04, NM-06): was `interface Cipher` in Cipher.cs. .NET interface names start with I.
/// <summary>
/// Cipher functions.
/// </summary>
internal interface ICipher
{
	/// <summary>
	/// Encrypts plaintext using the cipher key k of 32 bytes
	/// and an 8-byte unsigned integer nonce n which must be
	/// unique for the key k. Writes the result into ciphertext
	/// parameter and returns the number of bytes written. Encryption
	/// must be done with an "AEAD" encryption mode with the
	/// associated data ad and results in a ciphertext that is the
	/// same size as the plaintext plus 16 bytes for authentication data.
	/// </summary>
	public int Encrypt(ReadOnlySpan<byte> k, ulong n, ReadOnlySpan<byte> ad, ReadOnlySpan<byte> plaintext, Span<byte> ciphertext);

	/// <summary>
	/// Decrypts ciphertext using a cipher key k of 32 bytes,
	/// an 8-byte unsigned integer nonce n, and associated data ad.
	/// Reads the result into plaintext parameter and returns the
	/// number of bytes read, unless authentication fails, in which
	/// case an error is signaled to the caller.
	/// </summary>
	public int Decrypt(ReadOnlySpan<byte> k, ulong n, ReadOnlySpan<byte> ad, ReadOnlySpan<byte> ciphertext, Span<byte> plaintext);
}
