namespace AskAI.Application.Shared.Models;

public enum ErrorType
{
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
    Busy
}

/// <summary>
/// An expected failure of a use case. <see cref="Message"/> is shown to the end user, so it is written in Spanish.
/// </summary>
public sealed record Error(ErrorType Type, string Code, string Message)
{
    public static Error Validation(string code, string message)
    {
        return new Error(ErrorType.Validation, code, message);
    }

    public static Error Unauthorized(string code, string message)
    {
        return new Error(ErrorType.Unauthorized, code, message);
    }

    public static Error Forbidden(string code, string message)
    {
        return new Error(ErrorType.Forbidden, code, message);
    }

    public static Error NotFound(string code, string message)
    {
        return new Error(ErrorType.NotFound, code, message);
    }

    public static Error Conflict(string code, string message)
    {
        return new Error(ErrorType.Conflict, code, message);
    }

    public static Error Busy(string code, string message)
    {
        return new Error(ErrorType.Busy, code, message);
    }
}
