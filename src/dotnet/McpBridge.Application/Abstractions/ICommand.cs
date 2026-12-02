using McpBridge.SharedKernel.Results;

// TODO(L-1): generic folder; move to SharedKernel/Cqrs/ (Constitution V, decision D-5).
// TODO(L-13): one top-level type per file (decision D-2).
namespace McpBridge.Application.Abstractions;

/// <summary>A command changes state; one per feature folder.</summary>
public interface ICommand<TResult>;

public interface ICommandHandler<in TCommand, TResult> where TCommand : ICommand<TResult>
{
    public Task<Result<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken);
}
