using FluentAssertions;
using Infrastructure.Services;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace API.Tests.Infrastructure;

/// <summary>
/// The blacklist must persist a revocation for exactly as long as the access
/// token is still valid, and must behave identically on the distributed memory
/// cache used locally and on Redis in production (both implement
/// <see cref="IDistributedCache"/>).
/// </summary>
public class TokenBlacklistServiceTests
{
    private static TokenBlacklistService CreateService()
        => new(new MemoryDistributedCache(
            Options.Create(new MemoryDistributedCacheOptions())));

    [Fact]
    public async Task Revoked_token_is_reported_as_revoked()
    {
        var service = CreateService();

        await service.RevokeAsync("token-1", DateTime.UtcNow.AddMinutes(5));

        (await service.IsRevokedAsync("token-1")).Should().BeTrue();
    }

    [Fact]
    public async Task Unknown_token_is_not_revoked()
    {
        var service = CreateService();

        (await service.IsRevokedAsync("never-revoked")).Should().BeFalse();
    }

    [Fact]
    public async Task Already_expired_token_is_not_stored()
    {
        var service = CreateService();

        await service.RevokeAsync("expired", DateTime.UtcNow.AddSeconds(-1));

        (await service.IsRevokedAsync("expired")).Should().BeFalse();
    }
}
