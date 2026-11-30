using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace API.Exceptions.Mappings;

/// <summary>
/// An upstream dependency (database, SMTP, broker) did not answer in time.
/// The client can retry, so 504 is more useful than a generic 500.
/// </summary>
public sealed class TimeoutExceptionMapping : IExceptionMapping
{
    public bool CanHandle(Exception exception) => exception is TimeoutException;

    public ExceptionMappingResult Map(Exception exception) => new()
    {
        StatusCode = StatusCodes.Status504GatewayTimeout,
        Title = "The request timed out",
        Type = ProblemTypes.Timeout,
        Detail = "The operation took too long to complete. Please try again.",
        LogLevel = LogLevel.Warning,
    };
}
