namespace Application.Features.Users.Commands.Security.Disable2FA
{
    public sealed class Disable2FACommandValidator : AbstractValidator<Disable2FACommand>
    {
        public Disable2FACommandValidator()
        {
            RuleFor(x => x.UserId)
                .NotEmpty().WithMessage("User ID is required.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Password is required to disable two-factor authentication.");

            RuleFor(x => x.TotpCode)
                .NotEmpty().WithMessage("A valid two-factor code is required.")
                .Matches(@"^\d{6}$").WithMessage("The two-factor code must be 6 digits.");
        }
    }
}
