// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: modernized only, as listed on the next line.
// Modernized (NM-01, NM-02, NM-03, NM-04): why, where, how and the original code are in ../MODERNIZATION.md.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace Noise;

/// <summary>
/// AEAD_CHACHA20_POLY1305 from <see href="https://tools.ietf.org/html/rfc7539">RFC 7539</see>.
/// The 96-bit nonce is formed by encoding 32 bits
/// of zeros followed by little-endian encoding of n.
/// </summary>
internal sealed class ChaCha20Poly1305 : ICipher
{
	public int Encrypt(ReadOnlySpan<byte> k, ulong n, ReadOnlySpan<byte> ad, ReadOnlySpan<byte> plaintext, Span<byte> ciphertext)
	{
		Debug.Assert(k.Length == Aead.KeySize);
		Debug.Assert(ciphertext.Length >= plaintext.Length + Aead.TagSize);

		Span<byte> nonce = stackalloc byte[Aead.NonceSize];
		BinaryPrimitives.WriteUInt64LittleEndian(nonce[4..], n);

		int result = Libsodium.crypto_aead_chacha20poly1305_ietf_encrypt(
			ref MemoryMarshal.GetReference(ciphertext),
			out long length,
		 	ref MemoryMarshal.GetReference(plaintext),
			plaintext.Length,
			ref MemoryMarshal.GetReference(ad),
			ad.Length,
			IntPtr.Zero,
			ref MemoryMarshal.GetReference(nonce),
			ref MemoryMarshal.GetReference(k)
		);

		if (result != 0)
		{
			throw new CryptographicException("Encryption failed.");
		}

		Debug.Assert(length == plaintext.Length + Aead.TagSize);
		return (int)length;
	}

	public int Decrypt(ReadOnlySpan<byte> k, ulong n, ReadOnlySpan<byte> ad, ReadOnlySpan<byte> ciphertext, Span<byte> plaintext)
	{
		Debug.Assert(k.Length == Aead.KeySize);
		Debug.Assert(ciphertext.Length >= Aead.TagSize);
		Debug.Assert(plaintext.Length >= ciphertext.Length - Aead.TagSize);

		Span<byte> nonce = stackalloc byte[Aead.NonceSize];
		BinaryPrimitives.WriteUInt64LittleEndian(nonce[4..], n);

		int result = Libsodium.crypto_aead_chacha20poly1305_ietf_decrypt(
			ref MemoryMarshal.GetReference(plaintext),
			out long length,
			IntPtr.Zero,
			ref MemoryMarshal.GetReference(ciphertext),
			ciphertext.Length,
			ref MemoryMarshal.GetReference(ad),
			ad.Length,
			ref MemoryMarshal.GetReference(nonce),
			ref MemoryMarshal.GetReference(k)
		);

		if (result != 0)
		{
			throw new CryptographicException("Decryption failed.");
		}

		Debug.Assert(length == ciphertext.Length - Aead.TagSize);
		return (int)length;
	}
}
