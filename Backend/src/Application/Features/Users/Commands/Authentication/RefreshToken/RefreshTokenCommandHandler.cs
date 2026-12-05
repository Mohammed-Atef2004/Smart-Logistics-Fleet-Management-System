using Application.Features.Users.Services;
using Domain.Users;
using Domain.Users.Errors;
using Microsoft.AspNetCore.Http;

namespace Application.Features.Users.Commands.Authentication.RefreshToken
{
    /// <summary>
    /// Rotates a refresh token. The actual lookup, hashing, account check and
    /// persistence live in <see cref="ITokenService.RotateRefreshTokenAsync"/>;
    /// this handler turns the transport-agnostic result into the public API
    /// contract and records an audit entry.
    ///
    /// Every failure (missing, unknown, expired or already-rotated token) maps
    /// to the same <see cref="UserErrors.InvalidRefreshToken"/> error so the
    /// endpoint cannot be used to enumerate valid tokens.
    /// </summary>
    public sealed class RefreshTokenCommandHandler
                : IRequestHandler<RefreshTokenCommand, Result<RefreshTokenResponse>>
    {
        private readonly ITokenService _tokenService;
        private readonly IAuditService _auditService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public RefreshTokenCommandHandler(
            ITokenService tokenService,
            IAuditService auditService,
            IHttpContextAccessor httpContextAccessor)
        {
            _tokenService = tokenService;
            _auditService = auditService;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<Result<RefreshTokenResponse>> Handle(
            RefreshTokenCommand command,
            CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(command.RefreshToken))
                return Result<RefreshTokenResponse>.Failure(UserErrors.InvalidRefreshToken);

            var pair = await _tokenService.RotateRefreshTokenAsync(command.RefreshToken, ct);
            if (pair is null)
                return Result<RefreshTokenResponse>.Failure(UserErrors.InvalidRefreshToken);

            var ipAddress = _httpContextAccessor.HttpContext?
                .Connection.RemoteIpAddress?.ToString() ?? "unknown";

            await _auditService.LogAsync(new AuditEntry(
                ActorId: pair.UserId,
                Action: AuditActions.UserRefreshToken,
                EntityType: nameof(User),
                EntityId: pair.UserId,
                IpAddress: ipAddress,
                Succeeded: true), ct);

            return Result<RefreshTokenResponse>.Success(
                new RefreshTokenResponse(pair.AccessToken, pair.RefreshToken, pair.UserId));
        }
    }
}
