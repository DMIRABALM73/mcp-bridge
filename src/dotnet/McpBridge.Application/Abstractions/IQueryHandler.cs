// TODO(L-1): generic folder; move to SharedKernel/Cqrs/.
// TODO(L-13): one top-level type per file (decision D-2).
namespace McpBridge.Application.Abstractions;


/// <summary>A query reads state and never changes it.</summary>
public interface IQuery<TResult>;

public interface IQueryHandler<in TQuery, TResult> where TQuery : IQuery<TResult>
{
    public Task<TResult> HandleAsync(TQuery query, CancellationToken cancellationToken);
}
