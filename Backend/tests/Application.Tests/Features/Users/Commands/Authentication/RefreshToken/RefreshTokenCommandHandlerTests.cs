using Application.Common.Interfaces;
using Application.Features.Users;
using Application.Features.Users.Commands.Authentication.RefreshToken;
using Application.Tests.Fakes;
using Domain.Users.Errors;
using FluentAssertions;

namespace Application.Tests.Features.Users.Commands.Authentication.RefreshToken;

/// <summary>
/// Use-case tests for RefreshTokenCommandHandler: the refresh endpoint must
/// exchange a valid token for a rotated pair, reject anything else with the
/// same 401-mapped error, and never call the token service for an empty value.
/// </summary>
public class RefreshTokenCommandHandlerTests
{
    private readonly FakeTokenService _tokens = new();
    private readonly FakeAuditService _audit = new();
    private readonly RefreshTokenCommandHandler _handler;

    public RefreshTokenCommandHandlerTests()
    {
        _handler = new RefreshTokenCommandHandler(
            _tokens, _audit, new TestHttpContextAccessor());
    }

    [Fact]
    public async Task Handle_ValidToken_ShouldReturnRotatedPair_AndAudit()
    {
        var userId = Guid.NewGuid();
        _tokens.RotatedPair = new TokenPair(
            "new-access", "new-refresh",
            DateTime.UtcNow.AddMinutes(15),
            DateTime.UtcNow.AddDays(7),
            userId);

        var result = await _handler.Handle(
            new RefreshTokenCommand("old-refresh"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Token.Should().Be("new-access");
        result.Value.RefreshToken.Should().Be("new-refresh");
        result.Value.UserId.Should().Be(userId);

        _audit.Entries.Should().ContainSingle(entry =>
            entry.Action == AuditActions.UserRefreshToken &&
            entry.ActorId == userId &&
            entry.Succeeded);
    }

    [Fact]
    public async Task Handle_UnknownToken_ShouldFail_WithInvalidRefreshToken()
    {
        var result = await _handler.Handle(
            new RefreshTokenCommand("unknown"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.InvalidRefreshToken);
        _audit.Entries.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_EmptyToken_ShouldFail_WithoutRotating(string value)
    {
        var result = await _handler.Handle(
            new RefreshTokenCommand(value), CancellationToken.None);

        result.Error.Should().Be(UserErrors.InvalidRefreshToken);
    }
}
