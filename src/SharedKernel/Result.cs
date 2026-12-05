namespace RentalPlatform.SharedKernel;

/// <summary>Category of a failed operation; the API layer maps it to an HTTP status code.</summary>
public enum ErrorKind
{
    Validation,
    NotFound,
    Forbidden,
    Conflict,
}

/// <summary>A failure description that is safe to show to the client.</summary>
public sealed record AppError(ErrorKind Kind, string Message)
{
    public static AppError Validation(string message) => new(ErrorKind.Validation, message);

    public static AppError NotFound(string message) => new(ErrorKind.NotFound, message);

    public static AppError Forbidden(string message) => new(ErrorKind.Forbidden, message);

    public static AppError Conflict(string message) => new(ErrorKind.Conflict, message);
}

/// <summary>Outcome of an operation that can fail with an expected error instead of an exception.</summary>
public sealed record Result<T>(T? Value, AppError? Error)
{
    public bool IsSuccess => Error is null;

    public static implicit operator Result<T>(AppError error) => new(default, error);
}

/// <summary>Factory helpers for <see cref="Result{T}"/>.</summary>
public static class Result
{
    public static Result<T> Success<T>(T value) => new(value, null);

    public static Result<T> Failure<T>(AppError error) => new(default, error);

    /// <summary>Result for commands that return nothing on success.</summary>
    public static Result<Unit> Ok() => new(Unit.Value, null);
}

/// <summary>Empty value for results of commands without a payload.</summary>
public readonly record struct Unit
{
    public static readonly Unit Value;
}
