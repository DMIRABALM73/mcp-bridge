namespace McpBridge.SharedKernel.Results;

/// <summary>Outcome of an operation. Domain code returns results instead of throwing for business rules.</summary>
public class Result
{
    protected Result(ErrorInfo? error) => Error = error;

    public ErrorInfo? Error { get; }

    public bool IsSuccess => Error is null;

    public bool IsFailure => !IsSuccess;

    public static Result Success() => new(null);

    public static Result Failure(ErrorInfo error) => new(error);

    public static Result<T> Success<T>(T value) => Result<T>.Ok(value);

    public static Result<T> Failure<T>(ErrorInfo error) => Result<T>.Fail(error);
}

public sealed class Result<T> : Result
{
    // TODO(C-16): replace this backing field with an auto-property or the C# 14 field keyword.
    private readonly T? _value;

    private Result(T? value, ErrorInfo? error) : base(error) => _value = value;

    public T Value => IsSuccess ? _value! : throw new InvalidOperationException($"No value: {Error!.Code}");

    internal static Result<T> Ok(T value) => new(value, null);

    internal static Result<T> Fail(ErrorInfo error) => new(default, error);

    public static implicit operator Result<T>(T value) => Ok(value);

    public static implicit operator Result<T>(ErrorInfo error) => Fail(error);
}
