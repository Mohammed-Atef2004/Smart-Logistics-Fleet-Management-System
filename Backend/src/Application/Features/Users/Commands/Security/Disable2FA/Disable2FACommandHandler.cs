using Application.Features.Users.Services;
using Domain.Users;
using Domain.Users.Errors;
using Microsoft.AspNetCore.Http;

namespace Application.Features.Users.Commands.Security.Disable2FA
{
    public sealed class Disable2FACommandHandler : IRequestHandler<Disable2FACommand, Result>
    {
        private readonly IUserRepository _users;
        private readonly IIdentityService _identityService;
        private readonly IUnitOfWork _uow;
        private readonly ITotpService _totpService;
        private readonly IAuditService _audit;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public Disable2FACommandHandler(
            IUserRepository users,
            IIdentityService identityService,
            IUnitOfWork uow,
            ITotpService totpService,
            IAuditService audit,
            IHttpContextAccessor httpContextAccessor)
        {
            _users = users;
            _identityService = identityService;
            _uow = uow;
            _totpService = totpService;
            _audit = audit;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<Result> Handle(Disable2FACommand command, CancellationToken ct)
        {
            var ipAddress = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            var user = await _users.GetByIdAsync(command.UserId, ct);
            if (user is null)
                return Result.Failure(UserErrors.NotFound);

            var availabilityResult = user.CheckAvailability();
            if (availabilityResult.IsFailure)
                return availabilityResult;

            if (!user.IsTwoFactorEnabled || string.IsNullOrEmpty(user.TwoFactorSecret))
                return Result.Failure(UserErrors.TwoFactorNotEnabled);

            // Re-authenticate: a stolen access token alone must not be enough to
            // remove the second factor.
            var passwordValid = await _identityService.CheckPasswordAsync(user.Email.Value, command.Password, ct);
            if (!passwordValid)
            {
                var failedAttempt = user.RecordFailedLogin(ipAddress);
                if (failedAttempt.IsFailure)
                    return failedAttempt;

                _users.Update(user);
                await _uow.CompleteAsync(ct);

                await _audit.LogAsync(new AuditEntry(
                    ActorId: user.Id, Action: AuditActions.User2FADisabled,
                    EntityType: nameof(User), EntityId: user.Id,
                    IpAddress: ipAddress, Succeeded: false,
                    FailureReason: "Invalid password during 2FA disable."), ct);

                // Authenticated flow: wrong body password is 400, not 401.
                return Result.Failure(UserErrors.InvalidCurrentPassword);
            }

            if (!_totpService.Verify(user.TwoFactorSecret, command.TotpCode))
            {
                await _audit.LogAsync(new AuditEntry(
                    ActorId: user.Id, Action: AuditActions.User2FADisabled,
                    EntityType: nameof(User), EntityId: user.Id,
                    IpAddress: ipAddress, Succeeded: false,
                    FailureReason: "Invalid TOTP code during 2FA disable."), ct);

                return Result.Failure(UserErrors.InvalidTotpCode);
            }

            var result = user.DisableTwoFactor();
            if (result.IsFailure)
                return result;

            _users.Update(user);
            await _uow.CompleteAsync(ct);

            await _audit.LogAsync(new AuditEntry(
                ActorId: user.Id, Action: AuditActions.User2FADisabled,
                EntityType: nameof(User), EntityId: user.Id,
                IpAddress: ipAddress, Succeeded: true), ct);

            return Result.Success();
        }
    }
}
