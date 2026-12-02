// Origin: written for this project to replace a tuple in https://github.com/Metalnem/noise, commit ec4a88d (HandshakeState.cs).
// Changes: new file. See ../MODERNIZATION.md (NM-07).
// Part of the copied library (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md), under its MIT license (see ../LICENSE).

namespace Noise;

// Modernized (NM-07): was the tuple `(int BytesWritten, byte[] HandshakeHash, Transport Transport)`.
/// <summary>The result of writing one handshake message.</summary>
/// <param name="BytesWritten">The number of bytes written to the output buffer.</param>
/// <param name="HandshakeHash">The handshake hash after the last handshake message; otherwise null.</param>
/// <param name="Transport">The transport after the last handshake message; otherwise null.</param>
public readonly record struct HandshakeWriteResult(int BytesWritten, byte[] HandshakeHash, ITransport Transport);
