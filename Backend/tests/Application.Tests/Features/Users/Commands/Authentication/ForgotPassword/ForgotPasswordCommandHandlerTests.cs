using Application.Common.Settings;
using Application.Features.Users;
using Application.Features.Users.Commands.Authentication.ForgotPassword;
using Application.Tests.Fakes;
using Domain.Users;
using Domain.Users.ValueObjects;
using FluentAssertions;
using Microsoft.Extensions.Options;

namespace Application.Tests.Features.Users.Commands.Authentication.ForgotPassword;

/// <summary>
/// Use-case tests for ForgotPasswordCommandHandler. The handler must never
/// disclose whether an address exists: every "no mail" path returns success,
/// and the only observable difference is which mail (if any) was sent.
/// </summary>
public class ForgotPasswordCommandHandlerTests
{
    private const string UserEmail = "user@example.com";

    private readonly FakeUserRepository _repo = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeIdentityService _identity = new();
    private readonly FakeEmailService _email = new();
    private readonly FakeAuditService _audit = new();
    private readonly TestHttpContextAccessor _http = new();
    private readonly ForgotPasswordCommandHandler _handler;

    public ForgotPasswordCommandHandlerTests()
    {
        _handler = new ForgotPasswordCommandHandler(
            _repo,
            _identity,
            _email,
            _uow,
            Options.Create(new ApiSettings { BaseUrl = "https://localhost:7163" }),
            _http,
            _audit);
    }

    private static User CreateUser(bool confirmEmail = true, string email = UserEmail)
    {
        var user = User.Create(
            "identity-1",
            Domain.Users.ValueObjects.Email.Create(email).Value,
            Username.Create("username").Value,
            "John", "Doe", false, false).Value;

        if (confirmEmail)
            user.ConfirmEmail();

        return user;
    }

    private Task<Domain.SharedKernel.Result> Handle(string email = UserEmail)
        => _handler.Handle(new ForgotPasswordCommand(email), CancellationToken.None);

    [Fact]
    public async Task Handle_UnknownEmail_ShouldSucceed_AndSendNothing()
    {
        var result = await Handle();

        result.IsSuccess.Should().BeTrue();
        _email.SentCount.Should().Be(0);
        _audit.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_InvalidEmailFormat_ShouldSucceed_AndSendNothing()
    {
        var result = await Handle("not-an-email");

        result.IsSuccess.Should().BeTrue();
        _email.SentCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_ConfirmedUser_ShouldSendResetMail_AndAudit()
    {
        await _repo.AddAsync(CreateUser());

        var result = await Handle();

        result.IsSuccess.Should().BeTrue();
        _email.SentCount.Should().Be(1);
        _audit.Entries.Should().ContainSingle(e =>
            e.Action == AuditActions.UserForgotPassword
            && e.Succeeded
            && e.IpAddress == TestHttpContextAccessor.TestIp);
    }

    [Fact]
    public async Task Handle_UnconfirmedUser_ShouldSendActivationReminder_NotResetMail()
    {
        await _repo.AddAsync(CreateUser(confirmEmail: false));

        var result = await Handle();

        result.IsSuccess.Should().BeTrue();
        _email.SentCount.Should().Be(1);
        _audit.Entries.Should().ContainSingle(e =>
            e.Action == AuditActions.UserForgotPassword && e.Succeeded);
    }

    [Fact]
    public async Task Handle_DeletedUser_ShouldSucceed_AndSendNothing()
    {
        var user = CreateUser();
        user.Delete("GDPR request");
        await _repo.AddAsync(user);

        var result = await Handle();

        result.IsSuccess.Should().BeTrue();
        _email.SentCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_DeactivatedUser_ShouldSucceed_AndSendNothing()
    {
        var user = CreateUser();
        user.Deactivate("policy violation");
        await _repo.AddAsync(user);

        var result = await Handle();

        result.IsSuccess.Should().BeTrue();
        _email.SentCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_OrphanedIdentityUser_ShouldSucceed_AndAuditFailure()
    {
        await _repo.AddAsync(CreateUser());
        _identity.ThrowOnPasswordResetToken = true;

        var result = await Handle();

        // An orphaned domain user must look exactly like an unknown email.
        result.IsSuccess.Should().BeTrue();
        _email.SentCount.Should().Be(0);
        _audit.Entries.Should().ContainSingle(e =>
            e.Action == AuditActions.UserForgotPassword && !e.Succeeded);
    }

    [Fact]
    public async Task Handle_EmailDeliveryFailure_ShouldStillSucceed_AndAuditFailure()
    {
        await _repo.AddAsync(CreateUser());
        _email.FailAll = true;

        var result = await Handle();

        // Anti-enumeration: SMTP being down must not change the response.
        result.IsSuccess.Should().BeTrue();
        _audit.Entries.Should().ContainSingle(e =>
            e.Action == AuditActions.UserForgotPassword && !e.Succeeded);
    }
}
