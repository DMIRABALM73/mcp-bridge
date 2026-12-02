// TODO(L-13): one top-level type per file (decision D-2).
namespace McpBridge.Domain.Messaging.Chunking;

public readonly record struct ChunkSlice(uint Index, int Offset, int Length);

/// <summary>Splits a payload into chunks of at most maxChunkBytes; pads to 256-byte buckets when compressed (FR-003-06, 08).</summary>
public static class ChunkPlan
{
    public const int PadBucket = 256;

    public static IReadOnlyList<ChunkSlice> Split(int payloadLength, int maxChunkBytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(payloadLength);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxChunkBytes, 1);

        if (payloadLength == 0)
        {
            return [new ChunkSlice(0, 0, 0)];
        }

        var count = (payloadLength + maxChunkBytes - 1) / maxChunkBytes;
        var slices = new ChunkSlice[count];

        for (var i = 0; i < count; i++)
        {
            var offset = i * maxChunkBytes;
            slices[i] = new ChunkSlice((uint)i, offset, Math.Min(maxChunkBytes, payloadLength - offset));
        }

        return slices;
    }

    public static int PaddedLength(int length) => (length + PadBucket - 1) / PadBucket * PadBucket;
}
