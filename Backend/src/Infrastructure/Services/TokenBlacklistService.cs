using Application.Common.Interfaces;
using Microsoft.Extensions.Caching.Distributed;

namespace Infrastructure.Services;

/// <summary>
/// Distributed-cache implementation of the token blacklist.
///
/// <see cref="IDistributedCache"/> resolves to Redis when a connection string
/// is configured and to the in-process distributed memory cache otherwise, so
/// the same code works in local development and in a multi-instance deployment.
/// The entry lives exactly as long as the token would, so the cache never grows
/// beyond the set of tokens that are still valid somewhere.
/// </summary>
public sealed class TokenBlacklistService : ITokenBlacklistService
{
    private const string Prefix = "blacklist_jti_";
    private readonly IDistributedCache _cache;

    public TokenBlacklistService(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task RevokeAsync(string jti, DateTime tokenExpiry, CancellationToken ct = default)
    {
        var timeToLive = tokenExpiry - DateTime.UtcNow;
        if (timeToLive <= TimeSpan.Zero)
            return; // Already expired: nothing to blacklist.

        await _cache.SetStringAsync(
            Prefix + jti,
            "1",
            new DistributedCacheEntryOptions
            {
                // Absolute expiration keeps the key aligned with the token's
                // own expiry, even when the cache is shared by many instances.
                AbsoluteExpirationRelativeToNow = timeToLive,
            },
            ct);
    }

    public async Task<bool> IsRevokedAsync(string jti, CancellationToken ct = default)
        => await _cache.GetStringAsync(Prefix + jti, ct) is not null;
}
