// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: none apart from this header.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace Noise;

	internal static partial class Libsodium
	{
		private const string Name = "libsodium";

		public const int crypto_scalarmult_curve25519_BYTES = 32;
		public const int crypto_scalarmult_curve25519_SCALARBYTES = 32;

		public static readonly bool IsAes256GcmAvailable;

		static Libsodium()
		{
			if (sodium_init() == -1)
			{
				throw new CryptographicException("Failed to initialize libsodium.");
			}

			IsAes256GcmAvailable = crypto_aead_aes256gcm_is_available() == 1;
		}

		[LibraryImport(Name)]
		[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
		private static partial int sodium_init();

		[LibraryImport(Name)]
		[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
		private static partial int crypto_aead_aes256gcm_is_available();

		[LibraryImport(Name)]
		[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
		public static partial int crypto_aead_aes256gcm_encrypt(
			ref byte c,
			out long clen_p,
			ref byte m,
			long mlen,
			ref byte ad,
			long adlen,
			IntPtr nsec,
			ref byte npub,
			ref byte k
		);

		[LibraryImport(Name)]
		[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
		public static partial int crypto_aead_aes256gcm_decrypt(
			ref byte m,
			out long mlen_p,
			IntPtr nsec,
			ref byte c,
			long clen,
			ref byte ad,
			long adlen,
			ref byte npub,
			ref byte k
		);

		[LibraryImport(Name)]
		[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
		public static partial int crypto_aead_chacha20poly1305_ietf_encrypt(
			ref byte c,
			out long clen_p,
			ref byte m,
			long mlen,
			ref byte ad,
			long adlen,
			IntPtr nsec,
			ref byte npub,
			ref byte k
		);

		[LibraryImport(Name)]
		[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
		public static partial int crypto_aead_chacha20poly1305_ietf_decrypt(
			ref byte m,
			out long mlen_p,
			IntPtr nsec,
			ref byte c,
			long clen,
			ref byte ad,
			long adlen,
			ref byte npub,
			ref byte k
		);

		[LibraryImport(Name)]
		[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
		public static partial int crypto_scalarmult_curve25519_base(
			[Out] byte[] q,
			[In] byte[] n
		);

		[LibraryImport(Name)]
		[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
		public static partial int crypto_scalarmult_curve25519(
			ref byte q,
			ref byte n,
			ref byte p
		);

		[LibraryImport(Name)]
		[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
		public static partial int crypto_hash_sha256_init(
			IntPtr state
		);

		[LibraryImport(Name)]
		[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
		public static partial int crypto_hash_sha256_update(
			IntPtr state,
			ref byte @in,
			ulong inlen
		);

		[LibraryImport(Name)]
		[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
		public static partial int crypto_hash_sha256_final(
			IntPtr state,
			ref byte @out
		);

		[LibraryImport(Name)]
		[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
		public static partial int crypto_hash_sha512_init(
			IntPtr state
		);

		[LibraryImport(Name)]
		[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
		public static partial int crypto_hash_sha512_update(
			IntPtr state,
			ref byte @in,
			ulong inlen
		);

		[LibraryImport(Name)]
		[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
		public static partial int crypto_hash_sha512_final(
			IntPtr state,
			ref byte @out
		);

		[LibraryImport(Name)]
		[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
		public static partial int crypto_generichash_blake2b_init(
			IntPtr state,
			[In] byte[] key,
			UIntPtr keylen,
			UIntPtr outlen
		);

		[LibraryImport(Name)]
		[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
		public static partial int crypto_generichash_blake2b_update(
			IntPtr state,
			ref byte @in,
			ulong inlen
		);

		[LibraryImport(Name)]
		[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
		public static partial int crypto_generichash_blake2b_final(
			IntPtr state,
			ref byte @out,
			UIntPtr outlen
		);
	}
