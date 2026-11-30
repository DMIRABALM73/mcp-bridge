using McpBridge.Domain.Messaging.Chunking;
using McpBridge.SharedKernel.Errors;

namespace McpBridge.Domain.Tests.Messaging.Chunking;

// TODO(L-14): split into ChunkPlanTests and LemReassemblyTests.
public class ChunkingTests
{
    [Fact]
    public void SplitCoversThePayload()
    {
        var slices = ChunkPlan.Split(10, 4);
        Assert.Equal(3, slices.Count);
        Assert.Equal(2, slices[2].Length);
    }

    [Theory]
    [InlineData(1, 256)]
    [InlineData(256, 256)]
    [InlineData(257, 512)]
    public void PadsTo256ByteBuckets(int length, int padded) => Assert.Equal(padded, ChunkPlan.PaddedLength(length));

    [Fact]
    public void ReassemblesOutOfOrderAndRejectsDuplicates()
    {
        var r = new LemReassembly("m1", 2, DateTimeOffset.UnixEpoch, 1024);
        Assert.True(r.Add(1, 2, "lo"u8).IsSuccess);
        Assert.Equal(ProtocolErrorCode.E2eFailed, r.Add(1, 2, "lo"u8).Error!.Protocol);
        Assert.True(r.Add(0, 2, "hel"u8).IsSuccess);
        Assert.Equal("hello"u8.ToArray(), r.Payload());
    }
}
