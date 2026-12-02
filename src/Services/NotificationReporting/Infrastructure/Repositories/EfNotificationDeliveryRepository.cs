using EventBooking.NotificationReporting.Application.Abstractions;
using EventBooking.NotificationReporting.Domain.Notifications;
using EventBooking.NotificationReporting.Infrastructure.Persistence;

namespace EventBooking.NotificationReporting.Infrastructure.Repositories;

public sealed class EfNotificationDeliveryRepository(NotificationDbContext dbContext) : INotificationDeliveryRepository
{
    public async Task AddAsync(NotificationDelivery delivery, CancellationToken cancellationToken = default) =>
        await dbContext.Deliveries.AddAsync(delivery, cancellationToken);
}
