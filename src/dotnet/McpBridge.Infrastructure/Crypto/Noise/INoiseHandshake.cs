namespace McpBridge.Infrastructure.Crypto.Noise;

/// <summary>
/// Wrapper over a maintained Noise library for Noise_XX_25519_ChaChaPoly_SHA256 (spec 001, tasks T001-006).
/// Never hand-write the primitives. Implementation lands with the M1 spike-week library decision.
/// </summary>
public interface INoiseHandshake
{
    const string ProtocolName = "Noise_XX_25519_ChaChaPoly_SHA256";
    const string HopLabel = "mcpbridge/v1/hop";
    const string E2eLabel = "mcpbridge/v1/e2e";

    /// <summary>Current handshake hash h, used as the channel binding for identity signatures.</summary>
    ReadOnlyMemory<byte> HandshakeHash { get; }

    /// <summary>Write the next handshake message with an optional (encrypted) payload.</summary>
    byte[] WriteMessage(ReadOnlySpan<byte> payload);

    /// <summary>Read the peer's handshake message and return its decrypted payload.</summary>
    byte[] ReadMessage(ReadOnlySpan<byte> message);

    bool IsComplete { get; }
}
