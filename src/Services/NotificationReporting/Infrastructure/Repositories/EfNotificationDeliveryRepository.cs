using EventBooking.NotificationReporting.Application.Abstractions;
using EventBooking.NotificationReporting.Domain.Notifications;
using EventBooking.NotificationReporting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.NotificationReporting.Infrastructure.Repositories;

public sealed class EfNotificationDeliveryRepository(NotificationDbContext dbContext) : INotificationDeliveryRepository
{
    public async Task AddAsync(NotificationDelivery delivery, CancellationToken cancellationToken = default) =>
        await dbContext.Deliveries.AddAsync(delivery, cancellationToken);

    public async Task<(IReadOnlyList<NotificationDelivery> Items, int TotalCount)> GetInboxPageAsync(
        Guid userId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Deliveries
            .Where(d => d.RecipientUserId == userId && d.Channel == NotificationChannel.InApp)
            .OrderByDescending(d => d.DeliveredAt);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, totalCount);
    }

    public Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Deliveries.CountAsync(
            d => d.RecipientUserId == userId && d.Channel == NotificationChannel.InApp && !d.IsRead, cancellationToken);

    public Task<NotificationDelivery?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Deliveries.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public async Task<IReadOnlyList<NotificationDelivery>> GetUnreadAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.Deliveries
            .Where(d => d.RecipientUserId == userId && d.Channel == NotificationChannel.InApp && !d.IsRead)
            .ToListAsync(cancellationToken);
}
