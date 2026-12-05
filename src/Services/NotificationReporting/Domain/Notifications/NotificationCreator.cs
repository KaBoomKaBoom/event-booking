namespace EventBooking.NotificationReporting.Domain.Notifications;

/// <summary>
/// Factory Method (17-design-patterns.md #12): each concrete creator knows how to shape the
/// channel-neutral <see cref="NotificationContent"/> into its own <see cref="NotificationProduct"/>.
/// Callers depend only on this abstract type, never on the concrete creators directly.
/// </summary>
public abstract class NotificationCreator
{
    public abstract NotificationChannel Channel { get; }

    public abstract NotificationProduct Create(Guid recipientUserId, string recipientContact, NotificationContent content);
}

public sealed class EmailNotificationCreator : NotificationCreator
{
    public override NotificationChannel Channel => NotificationChannel.Email;

    public override NotificationProduct Create(Guid recipientUserId, string recipientContact, NotificationContent content) =>
        new EmailNotificationProduct(recipientUserId, recipientContact, content.Subject, $"<p>{content.Body}</p>");
}

public sealed class SmsNotificationCreator : NotificationCreator
{
    public override NotificationChannel Channel => NotificationChannel.Sms;

    public override NotificationProduct Create(Guid recipientUserId, string recipientContact, NotificationContent content) =>
        new SmsNotificationProduct(recipientUserId, recipientContact, $"{content.Subject}: {content.Body}");
}

public sealed class PushNotificationCreator : NotificationCreator
{
    public override NotificationChannel Channel => NotificationChannel.Push;

    public override NotificationProduct Create(Guid recipientUserId, string recipientContact, NotificationContent content) =>
        new PushNotificationProduct(recipientUserId, recipientContact, content.Subject, content.Body);
}

public sealed class InAppNotificationCreator : NotificationCreator
{
    public override NotificationChannel Channel => NotificationChannel.InApp;

    public override NotificationProduct Create(Guid recipientUserId, string recipientContact, NotificationContent content) =>
        new InAppNotificationProduct(recipientUserId, recipientContact, content.Subject, content.Body);
}
