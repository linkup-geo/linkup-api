namespace Application.Common.Results;

public sealed record Error(ErrorType Type, string Code, string Message)
{
    public static Error Failure(string code, string message) => new(ErrorType.Failure, code, message);
    public static Error Validation(string code, string message) => new(ErrorType.Validation, code, message);
    public static Error Unauthorized(string code, string message) => new(ErrorType.Unauthorized, code, message);
    public static Error Forbidden(string code, string message) => new(ErrorType.Forbidden, code, message);
    public static Error NotFound(string code, string message) => new(ErrorType.NotFound, code, message);
    public static Error Conflict(string code, string message) => new(ErrorType.Conflict, code, message);
    public static Error TooManyRequests(string code, string message) => new(ErrorType.TooManyRequests, code, message);
}
