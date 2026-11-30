using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace API.Exceptions;

/// <summary>
/// Central exception handler built on ASP.NET Core's <see cref="IExceptionHandler"/>.
/// It resolves the first matching <see cref="IExceptionMapping"/>, logs with the
/// severity declared by that mapping, and writes a Problem Details response.
///
/// The handler is the single place that knows how to turn an exception into an
/// HTTP response; controllers and handlers keep using the Result pattern.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private const string ProblemContentType = "application/problem+json";

    private readonly IReadOnlyList<IExceptionMapping> _mappings;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        IEnumerable<IExceptionMapping> mappings,
        ILogger<GlobalExceptionHandler> logger)
    {
        // Materialised once so the lookup does not enumerate DI on every request.
        _mappings = mappings.ToArray();
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // The client went away. There is nobody to write to, and touching the
        // response can throw again; just record it at information level.
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            _logger.LogInformation(
                "Request {Method} {Path} was aborted by the client.",
                httpContext.Request.Method,
                httpContext.Request.Path);
            return true;
        }

        var mapping = _mappings.FirstOrDefault(candidate => candidate.CanHandle(exception));
        var result = mapping?.Map(exception) ?? ExceptionMappingResult.Unexpected();

        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;
        Log(httpContext, exception, result, traceId);

        // A response that already started cannot be replaced. The exception has
        // been logged; report it as handled so the middleware does not throw.
        if (httpContext.Response.HasStarted)
        {
            return true;
        }

        // Do not call Response.Clear(): CORS and security headers may already
        // have been added by outer middleware and must survive the error path.
        // The response has not started, so there is no body to discard.
        httpContext.Response.StatusCode = result.StatusCode;

        if (result.Errors is { Count: > 0 })
        {
            await WriteValidationProblemAsync(httpContext, result, traceId, cancellationToken);
            return true;
        }

        await WriteProblemAsync(httpContext, result, traceId, cancellationToken);
        return true;
    }

    private static Task WriteValidationProblemAsync(
        HttpContext httpContext,
        ExceptionMappingResult result,
        string traceId,
        CancellationToken cancellationToken)
    {
        var problem = new HttpValidationProblemDetails(
            result.Errors!.ToDictionary(pair => pair.Key, pair => pair.Value))
        {
            Status = result.StatusCode,
            Title = result.Title,
            Detail = result.Detail,
            Type = result.Type,
            Instance = httpContext.Request.Path,
        };

        problem.Extensions["traceId"] = traceId;

        return httpContext.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: ProblemContentType,
            cancellationToken: cancellationToken);
    }

    private static Task WriteProblemAsync(
        HttpContext httpContext,
        ExceptionMappingResult result,
        string traceId,
        CancellationToken cancellationToken)
    {
        var problem = new ProblemDetails
        {
            Status = result.StatusCode,
            Title = result.Title,
            Detail = result.Detail,
            Type = result.Type,
            Instance = httpContext.Request.Path,
        };

        problem.Extensions["traceId"] = traceId;

        return httpContext.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: ProblemContentType,
            cancellationToken: cancellationToken);
    }

    private void Log(
        HttpContext httpContext,
        Exception exception,
        ExceptionMappingResult result,
        string traceId)
    {
        if (result.LogLevel >= LogLevel.Error)
        {
            // Unexpected: keep the full exception (stack trace included) on the
            // server, where operators can read it, but never in the response.
            _logger.Log(
                result.LogLevel,
                exception,
                "Unhandled exception while processing {Method} {Path}. Status={StatusCode} TraceId={TraceId}",
                httpContext.Request.Method,
                httpContext.Request.Path,
                result.StatusCode,
                traceId);
            return;
        }

        // Expected client errors: no stack trace, no exception message, just
        // enough context to correlate the request with client reports.
        _logger.Log(
            result.LogLevel,
            "Request {Method} {Path} failed with {StatusCode} ({Title}). TraceId={TraceId}",
            httpContext.Request.Method,
            httpContext.Request.Path,
            result.StatusCode,
            result.Title,
            traceId);
    }
}
