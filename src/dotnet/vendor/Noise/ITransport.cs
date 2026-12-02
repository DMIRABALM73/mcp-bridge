// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: moved here from Transport.cs.
// Modernized (NM-01, NM-04, NM-06): why, where, how and the original code are in ../MODERNIZATION.md.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

namespace Noise;

// Modernized (NM-04, NM-06): was `interface Transport` in Transport.cs.
/// <summary>
/// A pair of <see href="https://noiseprotocol.org/noise.html#the-cipherstate-object">CipherState</see>
/// objects for encrypting transport messages.
/// </summary>
public interface ITransport : IDisposable
{
	/// <summary>
	/// Gets a value indicating whether the <see cref="ITransport"/> is one-way.
	/// </summary>
	/// <returns>True if the <see cref="ITransport"/> is one-way, false otherwise.</returns>
	/// <exception cref="ObjectDisposedException">
	/// Thrown if the current instance has already been disposed.
	/// </exception>
	public bool IsOneWay { get; }

	/// <summary>
	/// Encrypts the <paramref name="payload"/> and writes the result into <paramref name="messageBuffer"/>.
	/// </summary>
	/// <param name="payload">The payload to encrypt.</param>
	/// <param name="messageBuffer">The buffer for the encrypted message.</param>
	/// <returns>The ciphertext size in bytes.</returns>
	/// <exception cref="ObjectDisposedException">
	/// Thrown if the current instance has already been disposed.
	/// </exception>
	/// <exception cref="InvalidOperationException">
	/// Thrown if the responder has attempted to write a message to a one-way stream.
	/// </exception>
	/// <exception cref="ArgumentException">
	/// Thrown if the encrypted payload was greater than <see cref="Protocol.MaxMessageLength"/>
	/// bytes in length, or if the output buffer did not have enough space to hold the ciphertext.
	/// </exception>
	public int WriteMessage(ReadOnlySpan<byte> payload, Span<byte> messageBuffer);

	/// <summary>
	/// Decrypts the <paramref name="message"/> and writes the result into <paramref name="payloadBuffer"/>.
	/// </summary>
	/// <param name="message">The message to decrypt.</param>
	/// <param name="payloadBuffer">The buffer for the decrypted payload.</param>
	/// <returns>The plaintext size in bytes.</returns>
	/// <exception cref="ObjectDisposedException">
	/// Thrown if the current instance has already been disposed.
	/// </exception>
	/// <exception cref="InvalidOperationException">
	/// Thrown if the initiator has attempted to read a message from a one-way stream.
	/// </exception>
	/// <exception cref="ArgumentException">
	/// Thrown if the message was greater than <see cref="Protocol.MaxMessageLength"/>
	/// bytes in length, or if the output buffer did not have enough space to hold the plaintext.
	/// </exception>
	/// <exception cref="System.Security.Cryptography.CryptographicException">
	/// Thrown if the decryption of the message has failed.
	/// </exception>
	public int ReadMessage(ReadOnlySpan<byte> message, Span<byte> payloadBuffer);

	/// <summary>
	/// Updates the symmetric key used to encrypt transport messages from
	/// initiator to responder using a one-way function, so that a compromise
	/// of keys will not decrypt older messages.
	/// </summary>
	/// <exception cref="ObjectDisposedException">
	/// Thrown if the current instance has already been disposed.
	/// </exception>
	public void RekeyInitiatorToResponder();

	/// <summary>
	/// Updates the symmetric key used to encrypt transport messages from
	/// responder to initiator using a one-way function, so that a compromise
	/// of keys will not decrypt older messages.
	/// </summary>
	/// <exception cref="ObjectDisposedException">
	/// Thrown if the current instance has already been disposed.
	/// </exception>
	/// <exception cref="InvalidOperationException">
	/// Thrown if the current instance is a one-way stream.
	/// </exception>
	public void RekeyResponderToInitiator();
}
