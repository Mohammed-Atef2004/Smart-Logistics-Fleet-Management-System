using API.Exceptions;
using Domain.SharedKernel;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace API.Errors;

/// <summary>
/// Single factory for every non-exception error response the API produces.
/// Controllers, the model binder and middleware all go through it so the
/// payload shape, status mapping and trace identifier stay identical.
///
/// The payload follows RFC 9457 (Problem Details). Machine-readable details
/// that do not fit the standard fields are surfaced as extensions:
/// <c>code</c> (the domain error code) and <c>traceId</c> (for log correlation).
/// </summary>
public static class ApiProblemDetails
{
    public const string ContentType = "application/problem+json";

    private const string UnexpectedDetail =
        "An unexpected error occurred while processing the request. Please try again later.";

    /// <summary>Builds a problem payload for a single domain error.</summary>
    public static ProblemDetails Create(Error error, HttpContext context)
    {
        var status = ErrorStatusMapper.GetStatusCode(error);

        var problem = new ProblemDetails
        {
            Status = status,
            Title = ProblemTypes.TitleFor(status),
            Type = ProblemTypes.ForStatus(status),
            // 500 means something internal went wrong; do not echo domain
            // messages that may describe implementation details.
            Detail = status == StatusCodes.Status500InternalServerError
                ? UnexpectedDetail
                : error.Message,
            Instance = context.Request.Path,
        };

        problem.Extensions["code"] = error.Code;
        problem.Extensions["traceId"] = TraceId(context);

        return problem;
    }

    /// <summary>
    /// Builds a problem payload for a failed <see cref="Result"/>. When the
    /// result is an <see cref="IValidationResult"/>, the individual errors are
    /// grouped by code and exposed in the standard <c>errors</c> field.
    /// </summary>
    public static ProblemDetails Create(Result result, HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.IsSuccess)
            throw new ArgumentException(
                "A successful result cannot be converted to an error response.",
                nameof(result));

        var problem = Create(result.Error, context);

        if (result is IValidationResult validationResult &&
            validationResult.Errors.Length > 0)
        {
            problem.Status = StatusCodes.Status400BadRequest;
            problem.Type = ProblemTypes.Validation;
            problem.Title = "Validation failed";

            problem.Extensions["errors"] = validationResult.Errors
                .GroupBy(error => string.IsNullOrWhiteSpace(error.Code) ? "Request" : error.Code)
                .ToDictionary(
                    group => group.Key,
                    group => group
                        .Select(error => error.Message)
                        .Distinct()
                        .ToArray());
        }

        return problem;
    }

    /// <summary>
    /// Builds a problem payload from an HTTP status alone. Used for responses
    /// that never reach MVC or the exception handler, such as an authentication
    /// challenge (401), an authorization failure (403) or a routing 404.
    /// </summary>
    public static ProblemDetails CreateForStatus(int statusCode, HttpContext context)
    {
        var (code, detail) = statusCode switch
        {
            401 => ("Auth.Unauthorized", "Authentication is required to access this resource."),
            403 => ("Auth.Forbidden", "You do not have permission to access this resource."),
            404 => ("Http.NotFound", "The requested resource could not be found."),
            405 => ("Http.MethodNotAllowed", "The HTTP method is not allowed for this resource."),
            406 => ("Http.NotAcceptable", "The requested representation is not acceptable."),
            415 => ("Http.UnsupportedMediaType", "The request media type is not supported."),
            429 => ("Http.TooManyRequests", "Too many requests. Please retry later."),
            _ => ("Http.Error", "The request could not be completed."),
        };

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = ProblemTypes.TitleFor(statusCode),
            Type = ProblemTypes.ForStatus(statusCode),
            Detail = detail,
            Instance = context.Request.Path,
        };

        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = TraceId(context);

        return problem;
    }

    /// <summary>
    /// <c>UseStatusCodePages</c> handler: fills in a Problem Details body for
    /// error responses that would otherwise be empty (401, 403, routing 404,
    /// 405, ...). The framework only calls this when the response has no body,
    /// so MVC and exception-handler payloads are never overwritten.
    /// </summary>
    public static Task WriteStatusCodeProblemAsync(StatusCodeContext context)
    {
        var httpContext = context.HttpContext;
        var problem = CreateForStatus(httpContext.Response.StatusCode, httpContext);

        return httpContext.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: ContentType,
            cancellationToken: httpContext.RequestAborted);
    }

    /// <summary>Wraps a failed result in an MVC result with the problem content type.</summary>
    public static IActionResult ToActionResult(Result result, HttpContext context) =>
        Wrap(Create(result, context));

    /// <summary>Wraps a domain error in an MVC result with the problem content type.</summary>
    public static IActionResult ToActionResult(Error error, HttpContext context) =>
        Wrap(Create(error, context));

    private static IActionResult Wrap(ProblemDetails problem) =>
        new ObjectResult(problem)
        {
            StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError,
            ContentTypes = { ContentType },
        };

    /// <summary>The same identifier the global exception handler writes.</summary>
    internal static string TraceId(HttpContext context) =>
        Activity.Current?.Id ?? context.TraceIdentifier;
}
