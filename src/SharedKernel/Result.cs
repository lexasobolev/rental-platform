namespace RentalPlatform.SharedKernel;

/// <summary>Outcome of an operation that can fail with a validation error instead of an exception.</summary>
public sealed record Result<T>(T? Value, string? Error)
{
    public bool IsSuccess => Error is null;
}

public static class Result
{
    public static Result<T> Success<T>(T value) => new(value, null);

    public static Result<T> Failure<T>(string error) => new(default, error);
}
