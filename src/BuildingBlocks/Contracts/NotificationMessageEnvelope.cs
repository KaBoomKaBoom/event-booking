namespace EventBooking.BuildingBlocks.Contracts;

/// <summary>
/// Versioned envelope for every message carried on the single RabbitMQ notification queue.
/// Catalog and Booking are the only producers; Notification &amp; Reporting is the sole consumer.
/// Not a general integration-event bus: never used to coordinate the booking or payment saga.
/// See docs/implementation/04-shared-contracts-and-messaging.md.
/// </summary>
/// <typeparam name="TPayload">One of the payload records in this namespace (e.g. <see cref="TicketIssuedPayload"/>).</typeparam>
public sealed record NotificationMessageEnvelope<TPayload>(
    Guid MessageId,
    string MessageType,
    int Version,
    DateTimeOffset OccurredAt,
    string Producer,
    Guid CorrelationId,
    string IdempotencyKey,
    TPayload Payload)
    where TPayload : notnull;

/// <summary>Stable message type names used in <see cref="NotificationMessageEnvelope{T}.MessageType"/>.</summary>
public static class NotificationMessageTypes
{
    public const string UserRegistered = "UserRegistered";
    public const string EventCancelled = "EventCancelled";
    public const string TicketIssued = "TicketIssued";
    public const string BookingCancelled = "BookingCancelled";
    public const string PaymentFailed = "PaymentFailed";
    public const string RefundCompleted = "RefundCompleted";
    public const string TicketScanned = "TicketScanned";
}

/// <summary>Producer identifiers used in <see cref="NotificationMessageEnvelope{T}.Producer"/>.</summary>
public static class NotificationProducers
{
    public const string Catalog = "catalog";
    public const string Booking = "booking";
}
