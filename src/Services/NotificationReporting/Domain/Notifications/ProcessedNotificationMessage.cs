namespace EventBooking.NotificationReporting.Domain.Notifications;

/// <summary>
/// Deduplication record keyed by the envelope's unique <c>MessageId</c> (CLAUDE.md "persists a
/// processed-message/deduplication record with a unique message identifier and acknowledges only after
/// the local delivery/projection effect commits"). Replaying the same message ten times must produce
/// exactly one effect; the consumer checks this table before dispatching to the Observer.
/// </summary>
public sealed class ProcessedNotificationMessage
{
    public Guid MessageId { get; private init; }
    public string MessageType { get; private init; } = string.Empty;
    public DateTimeOffset ProcessedAt { get; private init; }

    private ProcessedNotificationMessage() { }

    public static ProcessedNotificationMessage Create(Guid messageId, string messageType, DateTimeOffset now) => new()
    {
        MessageId = messageId,
        MessageType = messageType,
        ProcessedAt = now,
    };
}
