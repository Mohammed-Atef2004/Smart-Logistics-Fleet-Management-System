using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace API.Exceptions.Mappings;

/// <summary>
/// The caller is authenticated (or at least identified) but is not allowed to
/// perform the operation. <see cref="UnauthorizedAccessException"/> is the
/// .NET convention for denied access and maps to 403.
/// </summary>
public sealed class ForbiddenExceptionMapping : IExceptionMapping
{
    public bool CanHandle(Exception exception) => exception is UnauthorizedAccessException;

    public ExceptionMappingResult Map(Exception exception) => new()
    {
        StatusCode = StatusCodes.Status403Forbidden,
        Title = "Access denied",
        Type = ProblemTypes.Forbidden,
        Detail = "You do not have permission to access this resource.",
        LogLevel = LogLevel.Warning,
    };
}
