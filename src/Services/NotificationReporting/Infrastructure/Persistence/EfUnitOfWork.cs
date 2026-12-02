using EventBooking.NotificationReporting.Application.Abstractions;

namespace EventBooking.NotificationReporting.Infrastructure.Persistence;

public sealed class EfUnitOfWork(NotificationDbContext dbContext) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}
