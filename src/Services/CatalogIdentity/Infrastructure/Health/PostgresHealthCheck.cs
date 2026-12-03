using EventBooking.CatalogIdentity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace EventBooking.CatalogIdentity.Infrastructure.Health;

/// <summary>NFR-23 readiness: reuses the already-registered <see cref="CatalogDbContext"/> rather than opening a second connection.</summary>
public sealed class PostgresHealthCheck(CatalogDbContext dbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await dbContext.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Cannot connect to the catalog database.");
}
