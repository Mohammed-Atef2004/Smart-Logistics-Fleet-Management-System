using API.Errors;
using Domain.SharedKernel;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public abstract class ApiController : ControllerBase
{
    protected readonly ISender _sender;

    protected ApiController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Converts a failed <see cref="Result"/> into the shared Problem Details
    /// contract. The HTTP status is derived from the error code, so callers get
    /// 404 for missing resources and 409 for state conflicts instead of a
    /// blanket 400.
    /// </summary>
    protected IActionResult HandleFailure(Result result)
    {
        if (result.IsSuccess)
            throw new InvalidOperationException(
                "HandleFailure was called with a successful result.");

        return this.ToProblemResult(result);
    }
}
