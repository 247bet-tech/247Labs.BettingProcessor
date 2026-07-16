using Labs247.Errors;
using Labs247.Errors.Catalog;
using Labs247.Errors.Exceptions;

namespace ServiceTemplate.Common.Exceptions;

public abstract class ServiceException : Labs247ApiException
{
    protected ServiceException(AppStatusCode appStatusCode, string message, Exception? innerException = null)
        : base(appStatusCode, message, innerException) { }

    public override ErrorResponse CreateResponse(string? traceId = null) =>
        base.CreateResponse(traceId) with { Details = Message, Timestamp = DateTime.UtcNow, Data = string.Empty };
}

public sealed class NotFoundException : ServiceException
{
    private NotFoundException(string message) : base(AppStatusCode.NotFound, message) { }
    public static NotFoundException For(string resourceName, object id) => new($"{resourceName} '{id}' was not found.");
}

public sealed class ConflictException : ServiceException
{
    private ConflictException(string message) : base(AppStatusCode.Conflict, message) { }
    public static ConflictException For(string message) => new(message);
}

public sealed class ValidationException : ServiceException
{
    public IDictionary<string, string[]> Errors { get; }

    private ValidationException(string message, IDictionary<string, string[]>? errors)
        : base(AppStatusCode.UnprocessableEntity, message)
    {
        Errors = errors ?? new Dictionary<string, string[]>();
    }

    public static ValidationException For(string message, IDictionary<string, string[]>? errors = null) => new(message, errors);
}

public sealed class ForbiddenException : ServiceException
{
    private ForbiddenException(string message) : base(AppStatusCode.Forbidden, message) { }
    public static ForbiddenException Default() => new("You do not have permission to perform this action.");
    public static ForbiddenException For(string message) => new(message);
}

public sealed class UnauthorizedException : ServiceException
{
    private UnauthorizedException(string message) : base(AppStatusCode.Unauthorized, message) { }
    public static UnauthorizedException Default() => new("Authentication is required.");
}

public sealed class BadRequestException : ServiceException
{
    private BadRequestException(string message) : base(AppStatusCode.ValidationFailed, message) { }
    public static BadRequestException For(string message) => new(message);
}
