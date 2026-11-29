using Application.Features.Users.Services;
using Domain.Users;
using Domain.Users.Errors;
using Domain.Users.ValueObjects;
using Microsoft.AspNetCore.Http;

namespace Application.Features.Users.Commands.Authentication.ConfirmEmailChange
{
    public sealed class ConfirmEmailChangeCommandHandler : IRequestHandler<ConfirmEmailChangeCommand, Result>
    {
        private readonly IUserRepository _userRepository;
        private readonly IIdentityService _identityService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITokenService _tokenService;
        private readonly IAuditService _auditService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ConfirmEmailChangeCommandHandler(
            IUserRepository userRepository,
            IIdentityService identityService,
            IUnitOfWork unitOfWork,
            ITokenService tokenService,
            IHttpContextAccessor httpContextAccessor,
            IAuditService auditService)
        {
            _userRepository = userRepository;
            _identityService = identityService;
            _unitOfWork = unitOfWork;
            _auditService = auditService;
            _tokenService = tokenService;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<Result> Handle(ConfirmEmailChangeCommand command, CancellationToken ct)
        {
            var ipAddress = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            var user = await _userRepository.GetByIdAsync(command.UserId, ct);
            if (user is null)
                return Result.Failure(UserErrors.NotFound);

            var usable = user.EnsureAccountIsUsable();
            if (usable.IsFailure)
                return usable;

            // Validate the address BEFORE changing the identity record so a
            // malformed value can never leave Identity and the domain out of sync.
            var newEmailResult = Email.Create(command.NewEmail);
            if (newEmailResult.IsFailure)
                return Result.Failure(newEmailResult.Error);

            // The initiate-time uniqueness check is stale (TOCTOU): another
            // account may have claimed the address in the meantime.
            var isEmailTaken = await _userRepository.ExistsByEmailAsync(newEmailResult.Value, ct);
            if (isEmailTaken)
                return Result.Failure(RulesErrors.EmailMustBeUnique);

            var identityResult = await _identityService.ConfirmEmailChangeAsync(
                user.IdentityId,
                newEmailResult.Value.Value,
                command.Token,
                ct);

            if (identityResult.IsFailure)
                return Result.Failure(identityResult.Error);

            var updateResult = user.UpdateEmail(newEmailResult.Value, isEmailTaken: false);
            if (updateResult.IsFailure)
                return updateResult;

            _userRepository.Update(user);
            await _unitOfWork.CompleteAsync(ct);

            // The email address is part of the token identity: drop the refresh
            // token that was issued for the old address.
            await _tokenService.RevokeRefreshTokenAsync(user.IdentityId, ct);

            await _auditService.LogAsync(new AuditEntry(
                ActorId: user.Id,
                Action: AuditActions.UserChangeEmail,
                EntityType: nameof(User),
                EntityId: user.Id,
                IpAddress: ipAddress,
                Succeeded: true), ct);

            return Result.Success();
        }
    }
}
