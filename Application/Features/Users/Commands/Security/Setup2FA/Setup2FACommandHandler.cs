using Application.Features.Users.Services;
using Domain.Users;
using Domain.Users.Errors;

namespace Application.Features.Users.Commands.Security.Setup2FA
{
    public sealed class Setup2FACommandHandler
           : IRequestHandler<Setup2FACommand, Result<Setup2FAResponse>>
    {
        private readonly IUserRepository _userRepository;
        private readonly ITotpService _totpService;

        public Setup2FACommandHandler(IUserRepository userRepository, ITotpService totpService)
        {
            _userRepository = userRepository;
            _totpService = totpService;
        }

        public async Task<Result<Setup2FAResponse>> Handle(Setup2FACommand command, CancellationToken ct)
        {
            var user = await _userRepository.GetByIdAsync(command.UserId, ct);
            if (user is null)
                return Result<Setup2FAResponse>.Failure(UserErrors.NotFound);

            var availabilityResult = user.CheckAvailability();
            if (availabilityResult.IsFailure)
                return Result<Setup2FAResponse>.Failure(availabilityResult.Error);

            // Re-running setup while 2FA is active would silently invalidate the
            // authenticator the user already configured.
            if (user.IsTwoFactorEnabled)
                return Result<Setup2FAResponse>.Failure(UserErrors.TwoFactorAlreadyEnabled);

            var secret = _totpService.GenerateSecret();

            var qrCodeUri = _totpService.GenerateQrCodeUri(user.Email.Value, secret);

            return Result<Setup2FAResponse>.Success(new Setup2FAResponse(secret, qrCodeUri));
        }
    }

}
