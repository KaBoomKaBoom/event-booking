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
    public string Subject { get; private init; } = string.Empty;
    public string Body { get; private init; } = string.Empty;
    public bool IsRead { get; private set; }
    public DateTimeOffset? ReadAt { get; private set; }

    private NotificationDelivery() { }

    public static NotificationDelivery Sent(Guid sourceMessageId, Guid recipientUserId, NotificationChannel channel, string subject, string body, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        SourceMessageId = sourceMessageId,
        RecipientUserId = recipientUserId,
        Channel = channel,
        Status = NotificationDeliveryStatus.Sent,
        Subject = subject,
        Body = body,
        DeliveredAt = now,
    };

    public static NotificationDelivery Failed(Guid sourceMessageId, Guid recipientUserId, NotificationChannel channel, string reason, string subject, string body, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        SourceMessageId = sourceMessageId,
        RecipientUserId = recipientUserId,
        Channel = channel,
        Status = NotificationDeliveryStatus.Failed,
        FailureReason = reason,
        Subject = subject,
        Body = body,
        DeliveredAt = now,
    };

    /// <summary>Idempotent: marking an already-read notification read again is a no-op, not an error.</summary>
    public void MarkRead(DateTimeOffset now)
    {
        if (IsRead) return;
        IsRead = true;
        ReadAt = now;
    }
}
