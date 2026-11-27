// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: none apart from this header.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

using System;

namespace Noise;

	/// <summary>
	/// DH functions (and an associated constant).
	/// </summary>
	internal interface Dh
	{
    /// <summary>
    /// A constant specifying the size in bytes of public keys and DH outputs.
    /// For security reasons, DhLen must be 32 or greater.
    /// </summary>
    public int DhLen { get; }

    /// <summary>
    /// Generates a new Diffie-Hellman key pair.
    /// </summary>
    public KeyPair GenerateKeyPair();

    /// <summary>
    /// Generates a Diffie-Hellman key pair from the specified private key.
    /// </summary>
    public KeyPair GenerateKeyPair(ReadOnlySpan<byte> privateKey);

    /// <summary>
    /// Performs a Diffie-Hellman calculation between the private
    /// key in keyPair and the publicKey and writes an output
    /// sequence of bytes of length DhLen into sharedKey parameter.
    /// </summary>
    public void Dh(KeyPair keyPair, ReadOnlySpan<byte> publicKey, Span<byte> sharedKey);
	}
