// TODO(L-1): generic folder; move to SharedKernel/Cqrs/.
namespace McpBridge.Application.Abstractions;

public readonly record struct Unit
{
    public static readonly Unit Value;
}
