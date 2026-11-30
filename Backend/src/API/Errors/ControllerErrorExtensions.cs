using Domain.SharedKernel;
using Microsoft.AspNetCore.Mvc;

namespace API.Errors;

/// <summary>
/// Convenience extensions so any controller (including the ones that do not
/// inherit <c>ApiController</c>) can return the shared error contract with a
/// single line.
/// </summary>
public static class ControllerErrorExtensions
{
    /// <summary>Returns a Problem Details response for a failed result.</summary>
    public static IActionResult ToProblemResult(this ControllerBase controller, Result result) =>
        ApiProblemDetails.ToActionResult(result, controller.HttpContext);

    /// <summary>Returns a Problem Details response for a single domain error.</summary>
    public static IActionResult ToProblemResult(this ControllerBase controller, Error error) =>
        ApiProblemDetails.ToActionResult(error, controller.HttpContext);
}
