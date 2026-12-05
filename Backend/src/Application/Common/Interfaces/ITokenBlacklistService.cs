namespace Application.Common.Interfaces;

/// <summary>
/// Tracks access tokens that were revoked before their natural expiry.
/// Backed by a distributed cache (Redis in production), so a logout is honoured
/// across instances and survives an application restart.
/// </summary>
public interface ITokenBlacklistService
{
    Task RevokeAsync(string jti, DateTime tokenExpiry, CancellationToken ct = default);

    Task<bool> IsRevokedAsync(string jti, CancellationToken ct = default);
}
