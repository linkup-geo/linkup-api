namespace Application.Common.Results;

/// <summary>
/// Outcome of a use case. Expected failures are returned as an <see cref="Error"/>;
/// exceptions are reserved for bugs and infrastructure failures.
/// </summary>
public class Result
{
    protected Result(Error? error) => Error = error;

    public bool IsSuccess => Error is null;
    public bool IsFailure => Error is not null;

    /// <summary>The failure, or null when the result is a success.</summary>
    public Error? Error { get; }

    public static Result Success() => new(null);
    public static Result Failure(Error error) => new(error);
    public static Result<T> Success<T>(T value) => new(value);
    public static Result<T> Failure<T>(Error error) => new(error);

    public static implicit operator Result(Error error) => Failure(error);
}

public sealed class Result<T> : Result
{
    private readonly T? _value;

    internal Result(T value) : base(null) => _value = value;
    internal Result(Error error) : base(error) { }

    /// <summary>The value of a successful result. Throws when the result is a failure.</summary>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("A failed result has no value.");

    public static implicit operator Result<T>(T value) => new(value);
    public static implicit operator Result<T>(Error error) => new(error);
}
