using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace API.Exceptions;

/// <summary>
/// Immutable description of how a single exception should be surfaced to the
/// client. Mappings return this instead of writing to the response, so the
/// global handler stays the only place that knows about HTTP and logging.
/// </summary>
public sealed record ExceptionMappingResult
{
    /// <summary>HTTP status code to return.</summary>
    public required int StatusCode { get; init; }

    /// <summary>Short, human-readable summary of the problem.</summary>
    public required string Title { get; init; }

    /// <summary>Stable problem type URI (see <see cref="ProblemTypes"/>).</summary>
    public required string Type { get; init; }

    /// <summary>
    /// Safe, client-facing explanation. Never put exception messages or
    /// internal details here unless they are intentionally safe to expose.
    /// </summary>
    public string? Detail { get; init; }

    /// <summary>
    /// Validation failures grouped by property name. When present the handler
    /// emits an <c>HttpValidationProblemDetails</c> payload.
    /// </summary>
    public IReadOnlyDictionary<string, string[]>? Errors { get; init; }

    /// <summary>
    /// Severity used when the exception is logged. Expected client errors use
    /// <see cref="LogLevel.Information"/> or <see cref="LogLevel.Warning"/> so
    /// they do not pollute error dashboards.
    /// </summary>
    public LogLevel LogLevel { get; init; } = LogLevel.Error;

    /// <summary>
    /// Fallback used when no mapping matches. The detail is deliberately
    /// generic so internal exception messages and stack traces never leak.
    /// </summary>
    public static ExceptionMappingResult Unexpected() => new()
    {
        StatusCode = StatusCodes.Status500InternalServerError,
        Title = "An unexpected error occurred",
        Type = ProblemTypes.InternalServerError,
        Detail = "An unexpected error occurred while processing the request. Please try again later.",
        LogLevel = LogLevel.Error,
    };
}
