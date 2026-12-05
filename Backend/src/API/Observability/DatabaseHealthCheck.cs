using Infrastructure.Persistence.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace API.Observability;

/// <summary>
/// Readiness probe: the API can serve traffic only when SQL Server answers a
/// connection attempt. <c>CanConnectAsync</c> reuses a pooled connection, so
/// the probe is cheap enough to run every few seconds.
/// </summary>
public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly AppDbContext _dbContext;

    public DatabaseHealthCheck(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);

            return canConnect
                ? HealthCheckResult.Healthy("SQL Server is reachable.")
                : HealthCheckResult.Unhealthy("SQL Server is not reachable.");
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy("SQL Server health check failed.", exception);
        }
    }
}
