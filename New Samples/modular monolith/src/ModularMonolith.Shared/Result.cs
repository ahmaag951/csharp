namespace ModularMonolith.Shared;

/// <summary>
/// Simple result wrapper used by module contracts to return success/failure
/// without throwing exceptions across module boundaries.
/// </summary>
public class Result<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public string? Error { get; }

    private Result(bool isSuccess, T? value, string? error)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }

    public static Result<T> Success(T value) => new(true, value, null);
    public static Result<T> Failure(string error) => new(false, default, error);

    public override string ToString() =>
        IsSuccess ? $"Success: {Value}" : $"Failure: {Error}";
}
