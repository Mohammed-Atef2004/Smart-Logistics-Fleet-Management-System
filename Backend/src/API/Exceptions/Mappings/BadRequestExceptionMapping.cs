using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace API.Exceptions.Mappings;

/// <summary>
/// Malformed request data. Argument/format failures from value objects, JSON
/// deserialization errors and ASP.NET Core bad-request exceptions all mean the
/// caller sent something the API cannot process, so they map to 400.
/// </summary>
public sealed class BadRequestExceptionMapping : IExceptionMapping
{
    public bool CanHandle(Exception exception) =>
        exception is ArgumentException
            or FormatException
            or BadHttpRequestException
            or JsonException;

    public ExceptionMappingResult Map(Exception exception)
    {
        // BadHttpRequestException carries a more specific status (for example
        // 413 when the body is too large), so honour it when present.
        var statusCode = exception is BadHttpRequestException badRequest
            ? badRequest.StatusCode
            : StatusCodes.Status400BadRequest;

        return new ExceptionMappingResult
        {
            StatusCode = statusCode,
            Title = "The request is invalid",
            Type = ProblemTypes.BadRequest,
            Detail = "The request could not be processed because it contains invalid data.",
            LogLevel = LogLevel.Information,
        };
    }
}
