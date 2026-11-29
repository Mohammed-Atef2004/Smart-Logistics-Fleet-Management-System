using Application.Features.Users;
using Application.Features.Users.Commands.Authentication.ConfirmEmailChange;
using Application.Tests.Fakes;
using Domain.Users;
using Domain.Users.Errors;
using Domain.Users.ValueObjects;
using FluentAssertions;

namespace Application.Tests.Features.Users.Commands.Authentication.ConfirmEmailChange;

/// <summary>
/// Use-case tests for ConfirmEmailChangeCommandHandler: the token is verified
/// by Identity, the address is re-validated against the current database state
/// (TOCTOU), and the refresh token issued for the old address is revoked.
/// </summary>
public class ConfirmEmailChangeCommandHandlerTests
{
    private const string OldEmail = "old@example.com";
    private const string NewEmail = "new@example.com";

    private readonly FakeUserRepository _repo = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeIdentityService _identity = new();
    private readonly FakeTokenService _tokens = new();
    private readonly FakeAuditService _audit = new();
    private readonly TestHttpContextAccessor _http = new();
    private readonly ConfirmEmailChangeCommandHandler _handler;
    private readonly User _user;

    public ConfirmEmailChangeCommandHandlerTests()
    {
        _handler = new ConfirmEmailChangeCommandHandler(
            _repo, _identity, _uow, _tokens, _http, _audit);

        _user = User.Create(
            "identity-1",
            Domain.Users.ValueObjects.Email.Create(OldEmail).Value,
            Username.Create("username").Value,
            "John", "Doe", false, false).Value;
        _user.ConfirmEmail();
    }

    private ConfirmEmailChangeCommand Command(string newEmail = NewEmail)
        => new(_user.Id, newEmail, "change-email-token");

    [Fact]
    public async Task Handle_ValidRequest_ShouldUpdateEmail_RevokeTokens_AndAudit()
    {
        await _repo.AddAsync(_user);

        var result = await _handler.Handle(Command(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _user.Email.Value.Should().Be(NewEmail);
        _repo.Updated.Should().ContainSingle();
        _tokens.RevokedUsers.Should().ContainSingle().Which.Should().Be("identity-1");
        _audit.Entries.Should().ContainSingle(e =>
            e.Action == AuditActions.UserChangeEmail
            && e.Succeeded
            && e.IpAddress == TestHttpContextAccessor.TestIp);
    }

    [Fact]
    public async Task Handle_InvalidNewEmail_ShouldFail_BeforeIdentity()
    {
        await _repo.AddAsync(_user);

        var result = await _handler.Handle(Command("not-an-email"), CancellationToken.None);

        result.Error.Should().Be(EmailErrors.InvalidFormat);
        _user.Email.Value.Should().Be(OldEmail);
        _repo.Updated.Should().BeEmpty();
        _tokens.RevokedUsers.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_EmailAlreadyTaken_ShouldFail_BeforeIdentity()
    {
        var other = User.Create(
            "identity-2",
            Domain.Users.ValueObjects.Email.Create(NewEmail).Value,
            Username.Create("other").Value,
            "Jane", "Doe", false, false).Value;

        await _repo.AddAsync(_user);
        await _repo.AddAsync(other);

        var result = await _handler.Handle(Command(), CancellationToken.None);

        result.Error.Should().Be(RulesErrors.EmailMustBeUnique);
        _user.Email.Value.Should().Be(OldEmail);
        _tokens.RevokedUsers.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_IdentityRejectsToken_ShouldFail_AndLeaveDomainUnchanged()
    {
        await _repo.AddAsync(_user);
        _identity.FailEmailChange = true;

        var result = await _handler.Handle(Command(), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        _user.Email.Value.Should().Be(OldEmail);
        _repo.Updated.Should().BeEmpty();
        _tokens.RevokedUsers.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_DeletedUser_ShouldFail()
    {
        _user.Delete("GDPR request");
        await _repo.AddAsync(_user);

        var result = await _handler.Handle(Command(), CancellationToken.None);

        result.Error.Should().Be(UserErrors.AccountDeleted);
    }

    [Fact]
    public async Task Handle_UnknownUser_ShouldFail()
    {
        var result = await _handler.Handle(
            new ConfirmEmailChangeCommand(Guid.NewGuid(), NewEmail, "token"),
            CancellationToken.None);

        result.Error.Should().Be(UserErrors.NotFound);
    }
}
