using EventBooking.NotificationReporting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace EventBooking.NotificationReporting.Infrastructure.Health;

/// <summary>NFR-23 readiness: reuses the already-registered <see cref="NotificationDbContext"/> rather than opening a second connection.</summary>
public sealed class PostgresHealthCheck(NotificationDbContext dbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await dbContext.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Cannot connect to the notification database.");
}
