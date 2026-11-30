using API.Errors;
using Application.Features.Users.Commands.Security.Confirm2FASetup;
using Application.Features.Users.Commands.Security.Disable2FA;
using Application.Features.Users.Commands.Security.Setup2FA;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace WebApi.Controllers;

[ApiController]
[Route("api/security")]
[Authorize]
public sealed class SecurityController : ControllerBase
{
    private readonly ISender _sender;

    public SecurityController(ISender sender) => _sender = sender;

    // Read "domain_user_id" from the token instead of sub
    // because sub holds the IdentityId (string), not the domain Guid
    private Guid CurrentUserId =>
     Guid.Parse(User.FindFirstValue("domain_user_id")
     ?? throw new UnauthorizedAccessException("User ID not found in claims"));

    [HttpGet("setup-2fa")]
    public async Task<IActionResult> SetupTwoFactor(CancellationToken ct)
    {
        var result = await _sender.Send(new Setup2FACommand(CurrentUserId), ct);
        if (result.IsSuccess)
            return Ok(result);
        return this.ToProblemResult(result.Error);
    }
    [HttpPost("confirm-2fa-setup")]
    public async Task<IActionResult> ConfirmTwoFactorSetup([FromBody] Confirm2FASetupRequest request, CancellationToken ct)
    {
        var result = await _sender.Send(new Confirm2FASetupCommand(
            CurrentUserId,
            request.TotpCode,
            request.NewSecret), ct);
        if (result.IsSuccess)
            return Ok("Two-Factor Authentication has been enabled successfully!");
        return this.ToProblemResult(result.Error);
    }

    [HttpPost("2fa/disable")]
    public async Task<IActionResult> Disable2FA(
        [FromBody] Disable2FARequest request,
        CancellationToken ct)
    {
        var result = await _sender.Send(
            new Disable2FACommand(CurrentUserId, request.Password, request.TotpCode), ct);
        if (result.IsSuccess)
            return NoContent();
        return this.ToProblemResult(result.Error);
    }
}
public record Confirm2FASetupRequest(string TotpCode, string NewSecret);
public record Disable2FARequest(string Password, string TotpCode);