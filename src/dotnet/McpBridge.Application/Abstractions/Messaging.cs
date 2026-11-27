using McpBridge.SharedKernel.Results;

namespace McpBridge.Application.Abstractions;

/// <summary>A command changes state; one per feature folder.</summary>
public interface ICommand<TResult>;

public interface ICommandHandler<in TCommand, TResult> where TCommand : ICommand<TResult>
{
    public Task<Result<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken);
}

/// <summary>A query reads state and never changes it.</summary>
public interface IQuery<TResult>;

public interface IQueryHandler<in TQuery, TResult> where TQuery : IQuery<TResult>
{
    public Task<TResult> HandleAsync(TQuery query, CancellationToken cancellationToken);
}

public readonly record struct Unit
{
    public static readonly Unit Value;
}
