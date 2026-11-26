// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: Rekey() only, marked below. It copied the wrong bytes into the new key, and it only asserted that a key was set.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

using System;
using System.Diagnostics;

namespace Noise
{
	/// <summary>
	/// A CipherState can encrypt and decrypt data based on its variables k
	/// (a cipher key of 32 bytes) and n (an 8-byte unsigned integer nonce).
	/// </summary>
	internal sealed class CipherState<CipherType> : IDisposable where CipherType : Cipher, new()
	{
		private const ulong MaxNonce = UInt64.MaxValue;

		private static readonly byte[] zeroLen = new byte[0];
		private static readonly byte[] zeros = new byte[32];

		private readonly CipherType cipher = new CipherType();
		private byte[] k;
		private ulong n;
		private bool disposed;

		/// <summary>
		/// Sets k = key. Sets n = 0.
		/// </summary>
		public void InitializeKey(ReadOnlySpan<byte> key)
		{
			Debug.Assert(key.Length == Aead.KeySize);

			k = k ?? new byte[Aead.KeySize];
			key.CopyTo(k);

			n = 0;
		}

		/// <summary>
		/// Returns true if k is non-empty, false otherwise.
		/// </summary>
		public bool HasKey()
		{
			return k != null;
		}

		/// <summary>
		/// Sets n = nonce. This function is used for handling out-of-order transport messages.
		/// </summary>
		public void SetNonce(ulong nonce)
		{
			n = nonce;
		}

		/// <summary>
		/// If k is non-empty returns ENCRYPT(k, n++, ad, plaintext).
		/// Otherwise copies the plaintext to the ciphertext parameter
		/// and returns the length of the plaintext.
		/// </summary>
		public int EncryptWithAd(ReadOnlySpan<byte> ad, ReadOnlySpan<byte> plaintext, Span<byte> ciphertext)
		{
			if (n == MaxNonce)
			{
				throw new OverflowException("Nonce has reached its maximum value.");
			}

			if (k == null)
			{
				plaintext.CopyTo(ciphertext);
				return plaintext.Length;
			}

			return cipher.Encrypt(k, n++, ad, plaintext, ciphertext);
		}

		/// <summary>
		/// If k is non-empty returns DECRYPT(k, n++, ad, ciphertext).
		/// Otherwise copies the ciphertext to the plaintext parameter and returns
		/// the length of the ciphertext. If an authentication failure occurs
		/// then n is not incremented and an error is signaled to the caller.
		/// </summary>
		public int DecryptWithAd(ReadOnlySpan<byte> ad, ReadOnlySpan<byte> ciphertext, Span<byte> plaintext)
		{
			if (n == MaxNonce)
			{
				throw new OverflowException("Nonce has reached its maximum value.");
			}

			if (k == null)
			{
				ciphertext.CopyTo(plaintext);
				return ciphertext.Length;
			}

			int bytesRead = cipher.Decrypt(k, n, ad, ciphertext, plaintext);
			++n;

			return bytesRead;
		}

		/// <summary>
		/// Sets k = REKEY(k).
		/// </summary>
		public void Rekey()
		{
			// Changed from upstream: Debug.Assert is removed from release builds, so a missing key was not caught there.
			if (!HasKey())
			{
				throw new InvalidOperationException("Cannot rekey before a key is set.");
			}

			Span<byte> key = stackalloc byte[Aead.KeySize + Aead.TagSize];
			cipher.Encrypt(k, MaxNonce, zeroLen, zeros, key);

			k = k ?? new byte[Aead.KeySize];
			// Changed from upstream: the new key is the first KeySize bytes (Noise spec, REKEY). Upstream's Slice(Aead.KeySize)
			// copied the 16-byte tag instead, which left half of the old key in place.
			key.Slice(0, Aead.KeySize).CopyTo(k);
		}

		public void Dispose()
		{
			if (!disposed)
			{
				Utilities.ZeroMemory(k);
				disposed = true;
			}
		}
	}
}
