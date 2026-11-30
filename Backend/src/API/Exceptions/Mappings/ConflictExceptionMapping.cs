using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace API.Exceptions.Mappings;

/// <summary>
/// The row was changed or deleted by another request between the read and the
/// write. This is a concurrency conflict, not a server fault, so it maps to 409.
/// </summary>
public sealed class ConflictExceptionMapping : IExceptionMapping
{
    public bool CanHandle(Exception exception) => exception is DbUpdateConcurrencyException;

    public ExceptionMappingResult Map(Exception exception) => new()
    {
        StatusCode = StatusCodes.Status409Conflict,
        Title = "The resource was modified by another request",
        Type = ProblemTypes.Conflict,
        Detail = "The resource was modified by another request. Reload it and try again.",
        LogLevel = LogLevel.Warning,
    };
}
