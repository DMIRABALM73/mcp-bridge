using Grpc.Core;
using McpBridge.Protocol.V1;

namespace McpBridge.Bridge.Host.Features.Channel;

// TODO(C-26): remove the task ids from this comment and the error messages.
/// <summary>gRPC binding of BridgeChannel (spec 003, tasks T003-006 and T003-010). Skeleton: not implemented yet.</summary>
public sealed class BridgeChannelGrpcService : BridgeChannel.BridgeChannelBase
{
    public override Task Control(IAsyncStreamReader<Frame> requestStream, IServerStreamWriter<Frame> responseStream, ServerCallContext context) =>
        throw new RpcException(new Status(StatusCode.Unimplemented, "Control: see specs/003-transport-framing/tasks.md"));

    public override Task Session(IAsyncStreamReader<Frame> requestStream, IServerStreamWriter<Frame> responseStream, ServerCallContext context) =>
        throw new RpcException(new Status(StatusCode.Unimplemented, "Session: see specs/003-transport-framing/tasks.md"));
}
