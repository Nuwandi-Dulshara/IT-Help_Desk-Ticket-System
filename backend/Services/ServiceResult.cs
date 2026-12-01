namespace ITHelpDesk.Services;

public class ServiceResult
{
    public bool Succeeded { get; init; }
    public string? Message { get; init; }
    public bool IsForbidden { get; init; }
    public bool IsNotFound { get; init; }

    public static ServiceResult Success(string? message = null) =>
        new() { Succeeded = true, Message = message };

    public static ServiceResult Failure(string message) =>
        new() { Succeeded = false, Message = message };

    public static ServiceResult Forbidden(string message = "You do not have permission to perform this operation.") =>
        new() { Succeeded = false, IsForbidden = true, Message = message };

    public static ServiceResult NotFound(string message = "The requested record could not be found.") =>
        new() { Succeeded = false, IsNotFound = true, Message = message };
}

public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; init; }

    public static ServiceResult<T> Success(T data, string? message = null) =>
        new() { Succeeded = true, Data = data, Message = message };

    public new static ServiceResult<T> Failure(string message) =>
        new() { Succeeded = false, Message = message };

    public new static ServiceResult<T> Forbidden(string message = "You do not have permission to perform this operation.") =>
        new() { Succeeded = false, IsForbidden = true, Message = message };

    public new static ServiceResult<T> NotFound(string message = "The requested record could not be found.") =>
        new() { Succeeded = false, IsNotFound = true, Message = message };
}

