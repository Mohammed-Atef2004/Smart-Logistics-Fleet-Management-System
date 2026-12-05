namespace Application.Features.Users.Commands.Authentication.RefreshToken
{
    public record RefreshTokenResponse(string Token, string RefreshToken, Guid UserId);
}
