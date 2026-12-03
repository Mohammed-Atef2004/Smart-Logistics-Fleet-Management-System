using Application.Features.Users;
using Application.Features.Users.Commands.Security.Disable2FA;
using Application.Tests.Fakes;
using Domain.Users;
using Domain.Users.Errors;
using Domain.Users.ValueObjects;
using FluentAssertions;

namespace Application.Tests.Features.Users.Commands.Security.Disable2FA;

/// <summary>
/// Disabling 2FA is a security downgrade: the handler must require a valid
/// password AND a valid TOTP code before removing the second factor.
/// </summary>
public class Disable2FACommandHandlerTests
{
    private const string Password = "Password1!";
    private const string Secret = "SECRET32BASE";

    private readonly FakeUserRepository _repo = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeIdentityService _identity = new();
    private readonly FakeTotpService _totp = new();
    private readonly FakeAuditService _audit = new();
    private readonly TestHttpContextAccessor _http = new();
    private readonly Disable2FACommandHandler _handler;
    private readonly User _user;

    public Disable2FACommandHandlerTests()
    {
        _handler = new Disable2FACommandHandler(_repo, _identity, _uow, _totp, _audit, _http);

        _user = User.Create(
            "identity-1",
            Email.Create("user@example.com").Value,
            Username.Create("username").Value,
            "John", "Doe", false, false).Value;
        _user.ConfirmEmail();
        _user.EnableTwoFactor(Secret);
        _identity.Seed("identity-1", "user@example.com", Password);
    }

    private Disable2FACommand Command(string password = Password, string code = "123456")
        => new(_user.Id, password, code);

    [Fact]
    public async Task Handle_ValidPasswordAndCode_ShouldDisable_AndAudit()
    {
        _totp.SetValid(Secret, "123456");
        await _repo.AddAsync(_user);

        var result = await _handler.Handle(Command(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _user.IsTwoFactorEnabled.Should().BeFalse();
        _user.TwoFactorSecret.Should().BeNull();
        _audit.Entries.Should().Contain(e =>
            e.Action == AuditActions.User2FADisabled
            && e.Succeeded
            && e.IpAddress == TestHttpContextAccessor.TestIp);
    }

    [Fact]
    public async Task Handle_WrongPassword_ShouldFail_AndKeepTwoFactorEnabled()
    {
        await _repo.AddAsync(_user);

        var result = await _handler.Handle(Command(password: "WrongPassword1!"), CancellationToken.None);

        result.Error.Should().Be(UserErrors.InvalidCurrentPassword);
        _user.IsTwoFactorEnabled.Should().BeTrue();
        _user.FailedLoginAttempts.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WrongTotpCode_ShouldFail_AndKeepTwoFactorEnabled()
    {
        await _repo.AddAsync(_user);

        var result = await _handler.Handle(Command(code: "000000"), CancellationToken.None);

        result.Error.Should().Be(UserErrors.InvalidTotpCode);
        _user.IsTwoFactorEnabled.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WhenTwoFactorNotEnabled_ShouldFail()
    {
        var user = User.Create(
            "identity-2",
            Email.Create("other@example.com").Value,
            Username.Create("other").Value,
            "Jane", "Doe", false, false).Value;
        await _repo.AddAsync(user);

        var result = await _handler.Handle(
            new Disable2FACommand(user.Id, Password, "123456"), CancellationToken.None);

        result.Error.Should().Be(UserErrors.TwoFactorNotEnabled);
    }

    [Fact]
    public async Task Handle_UnknownUser_ShouldFail()
    {
        var result = await _handler.Handle(
            new Disable2FACommand(Guid.NewGuid(), Password, "123456"), CancellationToken.None);

        result.Error.Should().Be(UserErrors.NotFound);
    }
}
