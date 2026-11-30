using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace API.Exceptions.Mappings;

/// <summary>
/// A requested resource does not exist. <see cref="KeyNotFoundException"/> is
/// the standard BCL exception for a missing lookup and maps to 404.
/// </summary>
public sealed class NotFoundExceptionMapping : IExceptionMapping
{
    public bool CanHandle(Exception exception) => exception is KeyNotFoundException;

    public ExceptionMappingResult Map(Exception exception) => new()
    {
        StatusCode = StatusCodes.Status404NotFound,
        Title = "Resource not found",
        Type = ProblemTypes.NotFound,
        Detail = "The requested resource could not be found.",
        LogLevel = LogLevel.Information,
    };
}
