using EventBooking.NotificationReporting.Domain.Notifications;

namespace EventBooking.NotificationReporting.Application.Abstractions;

/// <summary>Simulated channel delivery (CLAUDE.md "email, SMS, and push providers remain simulated"); returns false rather than throwing on a simulated failure.</summary>
public interface INotificationSender
{
    Task<bool> SendAsync(NotificationProduct product, CancellationToken cancellationToken);
}
