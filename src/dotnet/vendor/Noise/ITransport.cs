// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: none apart from this header.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

namespace Noise;

/// <summary>
/// A pair of <see href="https://noiseprotocol.org/noise.html#the-cipherstate-object">CipherState</see>
/// objects for encrypting transport messages.
/// </summary>
public interface ITransport : IDisposable
{
    /// <summary>
    /// Gets a value indicating whether the <see cref="ITransport"/> is one-way.
    /// </summary>
    public bool IsOneWay { get; }

    /// <summary>
    /// Encrypts the <paramref name="payload"/> and writes the result into <paramref name="messageBuffer"/>.
    /// </summary>
    public int WriteMessage(ReadOnlySpan<byte> payload, Span<byte> messageBuffer);

    /// <summary>
    /// Decrypts the <paramref name="message"/> and writes the result into <paramref name="payloadBuffer"/>.
    /// </summary>
    public int ReadMessage(ReadOnlySpan<byte> message, Span<byte> payloadBuffer);

    /// <summary>
    /// Updates the symmetric key used to encrypt transport messages from initiator to responder.
    /// </summary>
    public void RekeyInitiatorToResponder();

    /// <summary>
    /// Updates the symmetric key used to encrypt transport messages from responder to initiator.
    /// </summary>
    public void RekeyResponderToInitiator();
}
