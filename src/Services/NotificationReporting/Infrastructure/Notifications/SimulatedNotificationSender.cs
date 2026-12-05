using EventBooking.NotificationReporting.Application.Abstractions;
using EventBooking.NotificationReporting.Domain.Notifications;
using Microsoft.Extensions.Logging;

namespace EventBooking.NotificationReporting.Infrastructure.Notifications;

/// <summary>Simulated provider (CLAUDE.md "email, SMS, and push providers remain simulated" — never a real external integration); logs what would have been sent and always succeeds.</summary>
public sealed class SimulatedNotificationSender(ILogger<SimulatedNotificationSender> logger) : INotificationSender
{
    public Task<bool> SendAsync(NotificationProduct product, CancellationToken cancellationToken)
    {
        var summary = product switch
        {
            EmailNotificationProduct email => $"Email to {email.RecipientContact}: {email.Subject}",
            SmsNotificationProduct sms => $"SMS to {sms.RecipientContact}: {sms.Text}",
            PushNotificationProduct push => $"Push to user {push.RecipientUserId}: {push.Title}",
            InAppNotificationProduct inApp => $"In-app to user {inApp.RecipientUserId}: {inApp.Title}",
            _ => $"Unknown notification product type {product.GetType().Name}",
        };

        logger.LogInformation("Simulated send ({Channel}): {Summary}", product.Channel, summary);
        return Task.FromResult(true);
    }
}
