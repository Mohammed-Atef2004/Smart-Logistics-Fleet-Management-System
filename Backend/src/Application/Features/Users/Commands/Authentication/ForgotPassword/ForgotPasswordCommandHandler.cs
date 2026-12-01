using Application.Common;
using Application.Features.Users.Services;
using Application.Common.Settings;
using Domain.Users;
using Domain.Users.Errors;
using Domain.Users.ValueObjects;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text;

namespace Application.Features.Users.Commands.Authentication.ForgotPassword
{
    public sealed class ForgotPasswordCommandHandler : IRequestHandler<ForgotPasswordCommand, Result>
    {
        private readonly IUserRepository _userRepository;
        private readonly IIdentityService _identityService;
        private readonly IEmailService _emailService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditService _auditService;
        private readonly ApiSettings _apiSettings;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ForgotPasswordCommandHandler(
            IUserRepository userRepository,
            IIdentityService identityService,
            IEmailService emailService,
            IUnitOfWork unitOfWork,
            IOptions<ApiSettings> apiOptions,
            IHttpContextAccessor httpContextAccessor,
            IAuditService auditService)
        {
            _userRepository = userRepository;
            _identityService = identityService;
            _emailService = emailService;
            _unitOfWork = unitOfWork;
            _apiSettings = apiOptions.Value;
            _httpContextAccessor = httpContextAccessor;
            _auditService = auditService;
        }

        public async Task<Result> Handle(ForgotPasswordCommand command, CancellationToken ct)
        {
            var emailResult = Email.Create(command.Email);
            if (emailResult.IsFailure)
            {
                return Result.Success();
            }
            var user = await _userRepository.GetByEmailAsync(emailResult.Value, ct);
            if (user is null)
            {
                return Result.Success();
            }

            // Never leak account state: deleted or deactivated accounts get the
            // same generic response as an unknown email and receive no mail.
            if (user.IsDeleted || !user.IsActive)
                return Result.Success();

            if (!user.IsEmailConfirmed) 
            {
                var confirmToken = await _identityService.GenerateEmailConfirmationTokenAsync(user.IdentityId);
                byte[] confirmTokenBytes = Encoding.UTF8.GetBytes(confirmToken);
                string safeconfirmToken = Base64Url.Encode(confirmTokenBytes);
                var confirmationLink = $"{_apiSettings.BaseUrl}/api/authentication/confirm-email?" +
                    $"userId={user.Id}&" +
                    $"token={safeconfirmToken}";
                var confirmResult =await _emailService.SendActivationReminderEmailAsync
                    (user.Email.Value,
                    user.FullName.DisplayName,
                    confirmationLink);

                string? reason;
                if (confirmResult.IsFailure)
                {
                    reason = $"Email failed: {confirmResult.Error.Message}";
                }
                else
                {
                    reason = "User not confirmed; activation reminder sent.";
                }

                await _auditService.LogAsync(new AuditEntry(
                ActorId: user.Id,
                Action: AuditActions.UserForgotPassword,
                EntityType: "User",
                EntityId: user.Id,
                IpAddress: _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString(),
                Succeeded: confirmResult.IsSuccess,
                FailureReason: reason
                ), ct);

                return Result.Success();
            }

            string token;
            try
            {
                token = await _identityService.GeneratePasswordResetTokenAsync(user.Email.Value, ct);
            }
            catch (InvalidOperationException)
            {
                // Orphaned domain user (the identity record is gone). Treat it
                // like an unknown email instead of surfacing a 500.
                await _auditService.LogAsync(new AuditEntry(
                    ActorId: user.Id,
                    Action: AuditActions.UserForgotPassword,
                    EntityType: "User",
                    EntityId: user.Id,
                    IpAddress: _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString(),
                    Succeeded: false,
                    FailureReason: "Identity user not found."
                ), ct);
                return Result.Success();
            }

            if (string.IsNullOrEmpty(token))
            {
                await _auditService.LogAsync(new AuditEntry(
                    ActorId: user.Id,
                    Action: AuditActions.UserForgotPassword,
                    EntityType: "User",
                    EntityId: user.Id,
                    IpAddress: _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString(),
                    Succeeded: false,
                    FailureReason: "Failed to generate identity token."
                ), ct);
                await _unitOfWork.CompleteAsync(ct);
                return Result.Success();
            }

            byte[] tokenBytes = Encoding.UTF8.GetBytes(token);
            string safeToken = Base64Url.Encode(tokenBytes);
            var resetLink = $"{_apiSettings.BaseUrl}/api/authentication/reset-password?" +
                $"userId={user.Id}&" +
                $"token={safeToken}";

            var emailTask = await _emailService.SendPasswordResetEmailAsync(
                user.Email.Value,
                user.FullName.DisplayName,
                resetLink, 
                ct);

            await _auditService.LogAsync(new AuditEntry(
            ActorId: user.Id,
            Action: AuditActions.UserForgotPassword,
            EntityType: "User",
            EntityId: user.Id,
            IpAddress: _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString(),
            Succeeded: emailTask.IsSuccess,
            FailureReason: emailTask.IsFailure ? emailTask.Error.Message : null
            ), ct);
            await _unitOfWork.CompleteAsync(ct);

            // Always report success (anti-enumeration): a mail-delivery failure
            // is recorded in the audit trail above, but the caller must not be
            // able to tell "unknown email" from "known email, SMTP down".
            return Result.Success();
        }
    }
}