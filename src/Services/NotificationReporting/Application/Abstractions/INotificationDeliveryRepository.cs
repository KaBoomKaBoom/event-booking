using EventBooking.NotificationReporting.Domain.Notifications;

namespace EventBooking.NotificationReporting.Application.Abstractions;

public interface INotificationDeliveryRepository
{
    Task AddAsync(NotificationDelivery delivery, CancellationToken cancellationToken = default);
}
