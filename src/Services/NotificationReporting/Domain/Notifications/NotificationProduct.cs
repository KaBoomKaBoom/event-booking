using EventBooking.NotificationReporting.Domain.Common;

namespace EventBooking.NotificationReporting.Domain.Notifications;

/// <summary>Factory Method product (17-design-patterns.md #12): the channel-shaped, ready-to-send form of a notification. Sending it is an Infrastructure provider's job, not the product's own.</summary>
public abstract class NotificationProduct
{
    public Guid RecipientUserId { get; }
    public string RecipientContact { get; }
    public abstract NotificationChannel Channel { get; }

    protected NotificationProduct(Guid recipientUserId, string recipientContact)
    {
        if (string.IsNullOrWhiteSpace(recipientContact))
        {
            throw new DomainValidationException("A notification product requires a non-empty recipient contact.");
        }

        RecipientUserId = recipientUserId;
        RecipientContact = recipientContact;
    }
}

public sealed class EmailNotificationProduct(Guid recipientUserId, string recipientContact, string subject, string htmlBody)
    : NotificationProduct(recipientUserId, recipientContact)
{
    public override NotificationChannel Channel => NotificationChannel.Email;
    public string Subject { get; } = subject;
    public string HtmlBody { get; } = htmlBody;
}

public sealed class SmsNotificationProduct(Guid recipientUserId, string recipientContact, string text)
    : NotificationProduct(recipientUserId, recipientContact)
{
    public override NotificationChannel Channel => NotificationChannel.Sms;

    public string Text { get; } = text.Length > 160 ? text[..160] : text;
}

public sealed class PushNotificationProduct(Guid recipientUserId, string recipientContact, string title, string body)
    : NotificationProduct(recipientUserId, recipientContact)
{
    public override NotificationChannel Channel => NotificationChannel.Push;
    public string Title { get; } = title;
    public string Body { get; } = body;
}

public sealed class InAppNotificationProduct(Guid recipientUserId, string recipientContact, string title, string body)
    : NotificationProduct(recipientUserId, recipientContact)
{
    public override NotificationChannel Channel => NotificationChannel.InApp;
    public string Title { get; } = title;
    public string Body { get; } = body;
}
