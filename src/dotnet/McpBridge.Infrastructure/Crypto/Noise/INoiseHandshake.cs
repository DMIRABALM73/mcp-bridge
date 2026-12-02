namespace McpBridge.Infrastructure.Crypto.Noise;

// TODO(L-7): unused, and the Noise namespace segment can hide the vendored namespace.
// TODO(SEC-06): before use, add disposal and transport keys, pin the protocol name and discard the handshake after any error.
// TODO(C-26): remove the task id and milestone from this comment.
/// <summary>
/// Wrapper over a maintained Noise library for Noise_XX_25519_ChaChaPoly_SHA256 (spec 001, tasks T001-006).
/// Never hand-write the primitives. Implementation lands with the M1 spike-week library decision.
/// </summary>
public interface INoiseHandshake
{
    public const string ProtocolName = "Noise_XX_25519_ChaChaPoly_SHA256";
    public const string HopLabel = "mcpbridge/v1/hop";
    public const string E2eLabel = "mcpbridge/v1/e2e";

    /// <summary>Current handshake hash h, used as the channel binding for identity signatures.</summary>
    public ReadOnlyMemory<byte> HandshakeHash { get; }

    /// <summary>Write the next handshake message with an optional (encrypted) payload.</summary>
    public byte[] WriteMessage(ReadOnlySpan<byte> payload);

    /// <summary>Read the peer's handshake message and return its decrypted payload.</summary>
    public byte[] ReadMessage(ReadOnlySpan<byte> message);

    public bool IsComplete { get; }
}
