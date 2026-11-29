namespace Application.Features.Users.Commands.Authentication.Login
{
    public sealed record LoginResponse(
    string? Token,
    string? RefreshToken,
    Guid UserId,
    bool RequiresTwoFactor
);
}
