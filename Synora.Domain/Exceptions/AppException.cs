namespace Synora.Domain.Exceptions;

public abstract class AppException : Exception
{
    public int StatusCode { get; }
    public string Title { get; }

    protected AppException(string message, int statusCode, string title)
        : base(message)
    {
        StatusCode = statusCode;
        Title = title;
    }
}

public sealed class NotFoundException(string message)
    : AppException(message, 404, "Resource Not Found");

public sealed class ConflictException(string message)
    : AppException(message, 409, "Conflict");

public sealed class BadRequestException(string message)
    : AppException(message, 400, "Bad Request");

public sealed class UnauthorizedAppException(string message)
    : AppException(message, 401, "Unauthorized");

public sealed class ForbiddenException(string message)
    : AppException(message, 403, "Forbidden");

public sealed class FeatureNotConfiguredException(string message)
    : AppException(message, 501, "Integration Not Configured");
