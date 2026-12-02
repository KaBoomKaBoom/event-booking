using EventBooking.BuildingBlocks.Contracts;
using Microsoft.Extensions.Logging;

namespace EventBooking.NotificationReporting.Application.Events;

/// <summary>
/// Observer subscriber: the "audit" leg from 17-design-patterns.md #13. Kept deliberately simple — a
/// structured log entry per consumed message, correlated by <see cref="correlationId"/> and message ID,
/// rather than a dedicated audit table (the processed-message dedup row already gives a durable,
/// queryable record of every message this service has handled).
/// </summary>
public sealed class AuditSubscriber(ILogger<AuditSubscriber> logger) : INotificationEventSubscriber
{
    public Task HandleUserRegisteredAsync(UserRegisteredPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) =>
        LogAsync(NotificationMessageTypes.UserRegistered, messageId, correlationId);

    public Task HandleEventCancelledAsync(EventCancelledPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) =>
        LogAsync(NotificationMessageTypes.EventCancelled, messageId, correlationId);

    public Task HandleTicketIssuedAsync(TicketIssuedPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) =>
        LogAsync(NotificationMessageTypes.TicketIssued, messageId, correlationId);

    public Task HandleBookingCancelledAsync(BookingCancelledPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) =>
        LogAsync(NotificationMessageTypes.BookingCancelled, messageId, correlationId);

    public Task HandlePaymentFailedAsync(PaymentFailedPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) =>
        LogAsync(NotificationMessageTypes.PaymentFailed, messageId, correlationId);

    public Task HandleRefundCompletedAsync(RefundCompletedPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) =>
        LogAsync(NotificationMessageTypes.RefundCompleted, messageId, correlationId);

    private Task LogAsync(string messageType, Guid messageId, Guid correlationId)
    {
        logger.LogInformation("Audit: processed {MessageType} message {MessageId} (correlation {CorrelationId}).", messageType, messageId, correlationId);
        return Task.CompletedTask;
    }
}
