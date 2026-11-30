using API.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace API.Errors;

/// <summary>
/// Builds the response for model-binding failures raised by <c>[ApiController]</c>.
/// Keeping it in one place means manual <c>ValidationProblem</c> calls, MVC's
/// automatic 400 and the global exception handler all share the same shape.
/// </summary>
public static class ModelValidationProblem
{
    /// <summary>MVC <c>InvalidModelStateResponseFactory</c> implementation.</summary>
    public static IActionResult Create(ActionContext context)
    {
        var errors = context.ModelState
            .Where(entry => entry.Value is { Errors.Count: > 0 })
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors
                    .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage)
                        ? "The value is invalid."
                        : error.ErrorMessage)
                    .Distinct()
                    .ToArray());

        var problem = new HttpValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Validation failed",
            Type = ProblemTypes.Validation,
            Detail = "One or more validation errors occurred.",
            Instance = context.HttpContext.Request.Path,
        };

        problem.Extensions["traceId"] = ApiProblemDetails.TraceId(context.HttpContext);

        return new BadRequestObjectResult(problem)
        {
            ContentTypes = { ApiProblemDetails.ContentType },
        };
    }
}
