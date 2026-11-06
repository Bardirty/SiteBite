using Microsoft.Extensions.Diagnostics.HealthChecks;
using SiteBite.Infrastructure.Persistence;

namespace SiteBite.Api.Health;

public class DatabaseHealthCheck(AppDbContext dbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await dbContext.Database.CanConnectAsync(
                cancellationToken);

            return canConnect
                ? HealthCheckResult.Healthy("Database connection is healthy.")
                : HealthCheckResult.Unhealthy("Cannot connect to database.");
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy(
                "Database connection failed.",
                exception);
        }
    }
}