using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace API.Observability;

/// <summary>
/// Readiness probe for the distributed cache that backs the token blacklist.
///
/// The registration is the same whether <c>Redis:ConnectionString</c> points
/// at Redis or the in-process distributed memory cache is used. With Redis, a
/// failed round-trip throws and the API is marked not-ready instead of serving
/// traffic with a broken revocation list.
/// </summary>
public sealed class DistributedCacheHealthCheck : IHealthCheck
{
    // A key that is never written; the call only proves the cache answers.
    private const string ProbeKey = "health:distributed-cache:probe";

    private readonly IDistributedCache _cache;

    public DistributedCacheHealthCheck(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _cache.GetAsync(ProbeKey, cancellationToken);
            return HealthCheckResult.Healthy("The distributed cache is reachable.");
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy(
                "The distributed cache health check failed.",
                exception);
        }
    }
}
