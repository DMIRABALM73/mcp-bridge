using McpBridge.SharedKernel.Results;

namespace McpBridge.Application.Abstractions;

/// <summary>A command changes state; one per feature folder.</summary>
public interface ICommand<TResult>;

public interface ICommandHandler<in TCommand, TResult> where TCommand : ICommand<TResult>
{
    public Task<Result<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken);
}
