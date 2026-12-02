namespace EventBooking.NotificationReporting.Domain.Notifications;

public enum NotificationDeliveryStatus
{
    Sent,
    Failed,
}

/// <summary>One delivery attempt on one channel for one source message; CLAUDE.md "a failure in one channel/subscriber is isolated" — a Push failure never rolls back the Email row for the same message.</summary>
public sealed class NotificationDelivery
{
    public Guid Id { get; private init; }
    public Guid SourceMessageId { get; private init; }
    public Guid RecipientUserId { get; private init; }
    public NotificationChannel Channel { get; private init; }
    public NotificationDeliveryStatus Status { get; private init; }
    public string? FailureReason { get; private init; }
    public DateTimeOffset DeliveredAt { get; private init; }

    private NotificationDelivery() { }

    public static NotificationDelivery Sent(Guid sourceMessageId, Guid recipientUserId, NotificationChannel channel, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        SourceMessageId = sourceMessageId,
        RecipientUserId = recipientUserId,
        Channel = channel,
        Status = NotificationDeliveryStatus.Sent,
        DeliveredAt = now,
    };

    public static NotificationDelivery Failed(Guid sourceMessageId, Guid recipientUserId, NotificationChannel channel, string reason, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        SourceMessageId = sourceMessageId,
        RecipientUserId = recipientUserId,
        Channel = channel,
        Status = NotificationDeliveryStatus.Failed,
        FailureReason = reason,
        DeliveredAt = now,
    };
}
