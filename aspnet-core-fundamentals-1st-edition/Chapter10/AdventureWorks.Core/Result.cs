namespace AdventureWorks.Core;

public class Result
{
    public bool IsSuccess { get; protected init; }
    public string? Error { get; protected init; }

    public static Result Success() => new() { IsSuccess = true };
    public static Result Failure(string error) => new() { Error = error };
}

public class Result<T> : Result
{
    public T? Value { get; private init; }

    public static Result<T> Success(T value) => new() { IsSuccess = true, Value = value };
    public static new Result<T> Failure(string error) => new() { Error = error };
}
