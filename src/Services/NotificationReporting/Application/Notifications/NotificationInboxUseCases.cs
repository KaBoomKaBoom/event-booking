using EventBooking.NotificationReporting.Application.Abstractions;
using EventBooking.NotificationReporting.Application.Common;

namespace EventBooking.NotificationReporting.Application.Notifications;

public sealed record NotificationSummaryDto(Guid Id, string Subject, string Body, bool IsRead, DateTimeOffset DeliveredAt);

public sealed record GetMyNotificationsQuery(Guid UserId, int Page, int PageSize);

public sealed class GetMyNotificationsHandler(INotificationDeliveryRepository repository)
{
    public async Task<(IReadOnlyList<NotificationSummaryDto> Items, int TotalCount)> HandleAsync(GetMyNotificationsQuery query, CancellationToken cancellationToken)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;

        var (items, totalCount) = await repository.GetInboxPageAsync(query.UserId, page, pageSize, cancellationToken);
        return (items.Select(d => new NotificationSummaryDto(d.Id, d.Subject, d.Body, d.IsRead, d.DeliveredAt)).ToList(), totalCount);
    }
}

public sealed record GetUnreadCountQuery(Guid UserId);

public sealed class GetUnreadCountHandler(INotificationDeliveryRepository repository)
{
    public Task<int> HandleAsync(GetUnreadCountQuery query, CancellationToken cancellationToken) =>
        repository.GetUnreadCountAsync(query.UserId, cancellationToken);
}

public sealed record MarkNotificationReadCommand(Guid UserId, Guid NotificationId);

public sealed class MarkNotificationReadHandler(INotificationDeliveryRepository repository, IUnitOfWork unitOfWork, IClock clock)
{
    public async Task HandleAsync(MarkNotificationReadCommand command, CancellationToken cancellationToken)
    {
        var notification = await repository.GetByIdAsync(command.NotificationId, cancellationToken)
            ?? throw new ResourceNotFoundException("Notification not found.");

        if (notification.RecipientUserId != command.UserId)
        {
            throw new ForbiddenException("This notification does not belong to you.");
        }

        notification.MarkRead(clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

public sealed record MarkAllReadCommand(Guid UserId);

public sealed class MarkAllReadHandler(INotificationDeliveryRepository repository, IUnitOfWork unitOfWork, IClock clock)
{
    public async Task HandleAsync(MarkAllReadCommand command, CancellationToken cancellationToken)
    {
        var unread = await repository.GetUnreadAsync(command.UserId, cancellationToken);
        if (unread.Count == 0)
        {
            return;
        }

        var now = clock.UtcNow;
        foreach (var notification in unread)
        {
            notification.MarkRead(now);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
