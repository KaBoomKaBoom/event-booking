using EventBooking.NotificationReporting.Domain.Notifications;

namespace EventBooking.NotificationReporting.Application.Abstractions;

public interface INotificationDeliveryRepository
{
    Task AddAsync(NotificationDelivery delivery, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<NotificationDelivery> Items, int TotalCount)> GetInboxPageAsync(
        Guid userId, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<NotificationDelivery?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<NotificationDelivery>> GetUnreadAsync(Guid userId, CancellationToken cancellationToken = default);
}
