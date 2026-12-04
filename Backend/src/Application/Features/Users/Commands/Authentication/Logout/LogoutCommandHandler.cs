using Application.Features.Users.Services;
using Domain.Users.Errors;
using Microsoft.AspNetCore.Http;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Application.Features.Users.Commands.Authentication.Logout;

public sealed class LogoutCommandHandler : IRequestHandler<LogoutCommand, Result>
{
    private readonly ITokenService _tokenService;
    private readonly ITokenBlacklistService _blacklist;
    private readonly IAuditService _auditService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public LogoutCommandHandler(
        ITokenService tokenService,
        ITokenBlacklistService blacklist,
        IAuditService auditService,
        IHttpContextAccessor httpContextAccessor)
    {
        _tokenService = tokenService;
        _blacklist = blacklist;
        _auditService = auditService;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<Result> Handle(LogoutCommand request, CancellationToken ct)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        // Get the IdentityId from the sub claim to remove the refresh token
        var identityId = user?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                         ?? user?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                         ?? user?.Claims.FirstOrDefault(c => c.Type == "sub")?.Value;

        if (string.IsNullOrEmpty(identityId))
            return Result.Failure(UserErrors.NotAuthenticated);

        // Get the JTI to add it to the blacklist
        var jti = user?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;

        // Get the token expiry from the exp claim
        var expClaim = user?.FindFirst(JwtRegisteredClaimNames.Exp)?.Value;
        DateTime tokenExpiry;
        if (expClaim is not null && long.TryParse(expClaim, out var expSeconds))
        {
            tokenExpiry = DateTimeOffset.FromUnixTimeSeconds(expSeconds).UtcDateTime;
        }
        else
        {
            // Fallback when the claim is missing or malformed
            tokenExpiry = DateTime.UtcNow.AddMinutes(15);
        }

        // 1. Invalidate the access token immediately via the blacklist
        if (!string.IsNullOrEmpty(jti))
            await _blacklist.RevokeAsync(jti, tokenExpiry, ct);

        // 2. Remove the refresh token from the database
        await _tokenService.RevokeRefreshTokenAsync(identityId, ct);

        // 3. Audit the logout.
        var domainUserId = user?.FindFirst("domain_user_id")?.Value;
        if (Guid.TryParse(domainUserId, out var actorId))
        {
            await _auditService.LogAsync(new AuditEntry(
                ActorId: actorId,
                Action: AuditActions.UserLogout,
                EntityType: "User",
                EntityId: actorId,
                IpAddress: _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString(),
                Succeeded: true), ct);
        }

        return Result.Success();
    }
}
