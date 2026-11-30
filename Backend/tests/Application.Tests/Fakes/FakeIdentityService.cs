using Application.Common.Interfaces;
using Domain.SharedKernel;
using Domain.Users;

namespace Application.Tests.Fakes;

/// <summary>
/// In-memory IIdentityService. Stores plaintext passwords against the
/// "identity user" so CheckPasswordAsync behaves like the real one, and
/// records which identity users had their refresh token revoked.
/// </summary>
public sealed class FakeIdentityService : IIdentityService
{
    private readonly Dictionary<string, string> _passwordsByEmail = [];   // email -> password
    private readonly Dictionary<string, string> _emailsById = [];         // identityId -> email

    public List<string> RevokedRefreshTokens { get; } = [];
    public List<(string IdentityId, string RefreshToken)> UpdatedRefreshTokens { get; } = [];
    public List<(string Email, string UserName)> CreatedUsers { get; } = [];
    public List<(string IdentityId, UserRole Role)> AssignedRoles { get; } = [];
    public List<(string IdentityId, UserRole Role)> RemovedRoles { get; } = [];
    public List<string> DeletedUsers { get; } = [];

    /// <summary>Simulates an orphaned domain user (identity record is gone).</summary>
    public bool ThrowOnPasswordResetToken { get; set; }

    /// <summary>Forces ConfirmEmailChangeAsync to fail (stale/invalid token).</summary>
    public bool FailEmailChange { get; set; }

    /// <summary>Forces AssignRoleAsync to fail (identity store unavailable).</summary>
    public bool FailAssignRole { get; set; }

    /// <summary>Forces RemoveRoleAsync to fail (identity store unavailable).</summary>
    public bool FailRemoveRole { get; set; }

    /// <summary>Seeds an identity user. Password hashing is out of scope here.</summary>
    public void Seed(string identityId, string email, string password)
    {
        _emailsById[identityId] = email;
        _passwordsByEmail[email] = password;
    }

    public Task<Result<string>> CreateUserAsync(string email, string userName, string password, CancellationToken ct = default)
    {
        var identityId = Guid.NewGuid().ToString();
        _emailsById[identityId] = email;
        _passwordsByEmail[email] = password;
        CreatedUsers.Add((email, userName));
        return Task.FromResult(Result<string>.Success(identityId));
    }

    public Task<Result> DeleteUserAsync(string identityId, CancellationToken ct = default)
    {
        DeletedUsers.Add(identityId);
        return Task.FromResult(Result.Success());
    }

    public Task<Result> AssignRoleAsync(string identityId, UserRole role, CancellationToken ct = default)
    {
        if (FailAssignRole)
            return Task.FromResult(Result.Failure(
                new Error("Identity.AssignRoleFailed", "Identity role store unavailable.")));

        AssignedRoles.Add((identityId, role));
        return Task.FromResult(Result.Success());
    }

    public Task<Result> RemoveRoleAsync(string identityId, UserRole role, CancellationToken ct = default)
    {
        // Record the attempt first so tests can assert on rollback behaviour.
        RemovedRoles.Add((identityId, role));

        if (FailRemoveRole)
            return Task.FromResult(Result.Failure(
                new Error("Identity.RemoveRoleFailed", "Identity role store unavailable.")));

        return Task.FromResult(Result.Success());
    }

    public Task<bool> CheckPasswordAsync(string email, string password, CancellationToken ct = default)
        => Task.FromResult(_passwordsByEmail.TryGetValue(email, out var stored) && stored == password);

    public Task<Result> ChangePasswordAsync(string identityId, string currentPassword, string newPassword, CancellationToken ct = default)
    {
        var email = _emailsById[identityId];
        if (_passwordsByEmail[email] != currentPassword)
            return Task.FromResult(Result.Failure(new Error("Identity.WrongPassword", "Current password is incorrect.")));
        _passwordsByEmail[email] = newPassword;
        return Task.FromResult(Result.Success());
    }

    public Task<Result> ResetPasswordAsync(string identityId, string token, string newPassword, CancellationToken ct = default)
    {
        var email = _emailsById[identityId];
        _passwordsByEmail[email] = newPassword;
        return Task.FromResult(Result.Success());
    }

    public Task<string> GeneratePasswordResetTokenAsync(string email, CancellationToken ct = default)
    {
        if (ThrowOnPasswordResetToken)
            throw new InvalidOperationException("Identity user not found.");

        return Task.FromResult("reset-token");
    }

    public Task<bool> IsEmailConfirmedAsync(string identityId, CancellationToken ct = default) => Task.FromResult(true);
    public Task<string> GenerateEmailConfirmationTokenAsync(string identityId, CancellationToken ct = default) => Task.FromResult("confirm-token");
    public Task<Result> ConfirmEmailAsync(string identityId, string token, CancellationToken ct = default) => Task.FromResult(Result.Success());

    public Task<string> GenerateChangeEmailTokenAsync(string identityId, string newEmail, CancellationToken ct = default) => Task.FromResult("change-email-token");

    public Task<Result> ConfirmEmailChangeAsync(string identityId, string newEmail, string token, CancellationToken ct = default)
        => Task.FromResult(FailEmailChange
            ? Result.Failure(new Error("Identity.InvalidEmailChangeToken", "The email change token is invalid."))
            : Result.Success());

    public Task UpdateRefreshTokenAsync(string identityId, string refreshToken, CancellationToken ct = default)
    {
        UpdatedRefreshTokens.Add((identityId, refreshToken));
        return Task.CompletedTask;
    }

    /// <summary>Allows tests to make CheckPasswordAsync fail (wrong password).</summary>
    public void SetPassword(string email, string password) => _passwordsByEmail[email] = password;
}
