// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: modernized only, as listed on the next line.
// Modernized (NM-01, NM-02, NM-03, NM-04, NM-05, NM-06): why, where, how and the original code are in ../MODERNIZATION.md.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

using System.Diagnostics;

namespace Noise;

internal sealed class Transport<TCipher> : ITransport where TCipher : ICipher, new()
{
	private readonly bool initiator;
	private readonly CipherState<TCipher> c1;
	private readonly CipherState<TCipher> c2;
	private bool disposed;

	public Transport(bool initiator, CipherState<TCipher> c1, CipherState<TCipher> c2)
	{
		Exceptions.ThrowIfNull(c1, nameof(c1));

		this.initiator = initiator;
		this.c1 = c1;
		this.c2 = c2;
	}

	public bool IsOneWay
	{
		get
		{
			Exceptions.ThrowIfDisposed(disposed, nameof(Transport<>));
			return c2 == null;
		}
	}

	public int WriteMessage(ReadOnlySpan<byte> payload, Span<byte> messageBuffer)
	{
		Exceptions.ThrowIfDisposed(disposed, nameof(Transport<>));

		if (!initiator && IsOneWay)
		{
			throw new InvalidOperationException("Responder cannot write messages to a one-way stream.");
		}

		if (payload.Length + Aead.TagSize > Protocol.MaxMessageLength)
		{
			throw new ArgumentException($"Noise message must be less than or equal to {Protocol.MaxMessageLength} bytes in length.");
		}

		if (payload.Length + Aead.TagSize > messageBuffer.Length)
		{
			throw new ArgumentException("Message buffer does not have enough space to hold the ciphertext.");
		}

		var cipher = initiator ? c1 : c2;
		Debug.Assert(cipher.HasKey());

		return cipher.EncryptWithAd(null, payload, messageBuffer);
	}

	public int ReadMessage(ReadOnlySpan<byte> message, Span<byte> payloadBuffer)
	{
		Exceptions.ThrowIfDisposed(disposed, nameof(Transport<>));

		if (initiator && IsOneWay)
		{
			throw new InvalidOperationException("Initiator cannot read messages from a one-way stream.");
		}

		if (message.Length > Protocol.MaxMessageLength)
		{
			throw new ArgumentException($"Noise message must be less than or equal to {Protocol.MaxMessageLength} bytes in length.");
		}

		if (message.Length < Aead.TagSize)
		{
			throw new ArgumentException($"Noise message must be greater than or equal to {Aead.TagSize} bytes in length.");
		}

		if (message.Length - Aead.TagSize > payloadBuffer.Length)
		{
			throw new ArgumentException("Payload buffer does not have enough space to hold the plaintext.");
		}

		var cipher = initiator ? c2 : c1;
		Debug.Assert(cipher.HasKey());

		return cipher.DecryptWithAd(null, message, payloadBuffer);
	}

	public void RekeyInitiatorToResponder()
	{
		Exceptions.ThrowIfDisposed(disposed, nameof(Transport<>));

		c1.Rekey();
	}

	public void RekeyResponderToInitiator()
	{
		Exceptions.ThrowIfDisposed(disposed, nameof(Transport<>));

		if (IsOneWay)
		{
			throw new InvalidOperationException("Cannot rekey responder to initiator in a one-way stream.");
		}

		c2.Rekey();
	}

	public void Dispose()
	{
		if (!disposed)
		{
			c1.Dispose();
			c2?.Dispose();
			disposed = true;
		}
	}
}
