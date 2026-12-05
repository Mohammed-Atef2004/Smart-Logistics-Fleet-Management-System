namespace Application.Features.Users.Commands.Authentication.RefreshToken
{
    /// <summary>
    /// Exchanges a still-valid refresh token for a new access/refresh pair.
    /// The presented token is rotated on success, so it can never be reused.
    /// </summary>
    public record RefreshTokenCommand(string RefreshToken)
          : IRequest<Result<RefreshTokenResponse>>;
}
