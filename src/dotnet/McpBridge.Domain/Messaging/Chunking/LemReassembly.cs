using McpBridge.SharedKernel.Errors;
using McpBridge.SharedKernel.Results;

namespace McpBridge.Domain.Messaging.Chunking;

/// <summary>Collects the chunks of one message (in memory only; spec 003).</summary>
public sealed class LemReassembly
{
    private readonly byte[]?[] _chunks;
    private int _received;
    private long _bytes;

    public LemReassembly(string messageId, uint chunkCount, DateTimeOffset startedAt, ulong maxMessageBytes)
    {
        ArgumentOutOfRangeException.ThrowIfZero(chunkCount);
        MessageId = messageId;
        StartedAt = startedAt;
        MaxMessageBytes = maxMessageBytes;
        _chunks = new byte[]?[chunkCount];
    }

    public string MessageId { get; }

    public DateTimeOffset StartedAt { get; }

    public ulong MaxMessageBytes { get; }

    public bool IsComplete => _received == _chunks.Length;

    public Result Add(uint index, uint chunkCount, ReadOnlySpan<byte> data)
    {
        if (chunkCount != _chunks.Length || index >= chunkCount)
        {
            return Result.Failure(ErrorInfo.FromProtocol(ProtocolErrorCode.E2eFailed, "Chunk index or count does not match."));
        }

        if (_chunks[index] is not null)
        {
            return Result.Failure(ErrorInfo.FromProtocol(ProtocolErrorCode.E2eFailed, $"Duplicate chunk {index}."));
        }

        _bytes += data.Length;
        if ((ulong)_bytes > MaxMessageBytes)
        {
            return Result.Failure(ErrorInfo.FromProtocol(ProtocolErrorCode.MessageTooLarge, "Reassembled message exceeds max_message_bytes."));
        }

        _chunks[index] = data.ToArray();
        _received++;
        return Result.Success();
    }

    public bool IsExpired(DateTimeOffset now, TimeSpan timeout) => !IsComplete && now - StartedAt > timeout;

    public byte[] Payload()
    {
        if (!IsComplete)
        {
            throw new InvalidOperationException("Message is incomplete.");
        }

        var result = new byte[_bytes];
        var offset = 0;
        foreach (var chunk in _chunks)
        {
            chunk!.CopyTo(result, offset);
            offset += chunk.Length;
        }
        return result;
    }
}
