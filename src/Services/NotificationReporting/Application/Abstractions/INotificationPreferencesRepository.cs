using EventBooking.NotificationReporting.Domain.Notifications;

namespace EventBooking.NotificationReporting.Application.Abstractions;

public interface INotificationPreferencesRepository
{
    Task<NotificationPreferences?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task AddAsync(NotificationPreferences preferences, CancellationToken cancellationToken = default);
}
