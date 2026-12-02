using EventBooking.NotificationReporting.Application.Abstractions;
using EventBooking.NotificationReporting.Domain.Notifications;
using EventBooking.NotificationReporting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.NotificationReporting.Infrastructure.Repositories;

public sealed class EfNotificationPreferencesRepository(NotificationDbContext dbContext) : INotificationPreferencesRepository
{
    public Task<NotificationPreferences?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Preferences.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

    public async Task AddAsync(NotificationPreferences preferences, CancellationToken cancellationToken = default) =>
        await dbContext.Preferences.AddAsync(preferences, cancellationToken);
}
