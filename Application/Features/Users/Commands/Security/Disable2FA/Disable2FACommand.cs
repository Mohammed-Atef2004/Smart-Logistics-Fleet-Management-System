namespace Application.Features.Users.Commands.Security.Disable2FA
{
    /// <summary>
    /// Disabling 2FA is a security downgrade, so the caller must re-authenticate
    /// with both the account password and a valid TOTP code.
    /// </summary>
    public sealed record Disable2FACommand(
        Guid UserId,
        string Password,
        string TotpCode) : IRequest<Result>;
}
