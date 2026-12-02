using EventBooking.NotificationReporting.Application.Abstractions;
using EventBooking.NotificationReporting.Domain.Notifications;
using EventBooking.NotificationReporting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.NotificationReporting.Infrastructure.Repositories;

public sealed class EfProcessedMessageStore(NotificationDbContext dbContext) : IProcessedMessageStore
{
    public Task<bool> IsProcessedAsync(Guid messageId, CancellationToken cancellationToken = default) =>
        dbContext.ProcessedMessages.AnyAsync(m => m.MessageId == messageId, cancellationToken);

    public async Task MarkProcessedAsync(Guid messageId, string messageType, CancellationToken cancellationToken = default) =>
        await dbContext.ProcessedMessages.AddAsync(ProcessedNotificationMessage.Create(messageId, messageType, DateTimeOffset.UtcNow), cancellationToken);
}
