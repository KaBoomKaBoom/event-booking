using EventBooking.BuildingBlocks.Contracts;
using Microsoft.Extensions.Logging;

namespace EventBooking.NotificationReporting.Application.Events;

/// <summary>
/// Observer "DomainEventPublisher" (17-design-patterns.md #13): fans one consumed message out to every
/// registered subscriber (notification sending, reporting projections, audit logging), isolating each
/// subscriber's failure so one bad channel/projection never blocks the others (CLAUDE.md "a failure in
/// one channel/subscriber is isolated").
/// </summary>
public sealed class NotificationEventPublisher(IEnumerable<INotificationEventSubscriber> subscribers, ILogger<NotificationEventPublisher> logger)
{
    public Task PublishUserRegisteredAsync(UserRegisteredPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) =>
        DispatchAsync(messageId, (s, ct) => s.HandleUserRegisteredAsync(payload, messageId, correlationId, ct), cancellationToken);

    public Task PublishEventCancelledAsync(EventCancelledPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) =>
        DispatchAsync(messageId, (s, ct) => s.HandleEventCancelledAsync(payload, messageId, correlationId, ct), cancellationToken);

    public Task PublishTicketIssuedAsync(TicketIssuedPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) =>
        DispatchAsync(messageId, (s, ct) => s.HandleTicketIssuedAsync(payload, messageId, correlationId, ct), cancellationToken);

    public Task PublishBookingCancelledAsync(BookingCancelledPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) =>
        DispatchAsync(messageId, (s, ct) => s.HandleBookingCancelledAsync(payload, messageId, correlationId, ct), cancellationToken);

    public Task PublishPaymentFailedAsync(PaymentFailedPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) =>
        DispatchAsync(messageId, (s, ct) => s.HandlePaymentFailedAsync(payload, messageId, correlationId, ct), cancellationToken);

    public Task PublishRefundCompletedAsync(RefundCompletedPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) =>
        DispatchAsync(messageId, (s, ct) => s.HandleRefundCompletedAsync(payload, messageId, correlationId, ct), cancellationToken);

    public Task PublishTicketScannedAsync(TicketScannedPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) =>
        DispatchAsync(messageId, (s, ct) => s.HandleTicketScannedAsync(payload, messageId, correlationId, ct), cancellationToken);

    private async Task DispatchAsync(Guid messageId, Func<INotificationEventSubscriber, CancellationToken, Task> invoke, CancellationToken cancellationToken)
    {
        foreach (var subscriber in subscribers)
        {
            try
            {
                await invoke(subscriber, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Subscriber {Subscriber} failed while handling message {MessageId}; other subscribers still ran.", subscriber.GetType().Name, messageId);
            }
        }
    }
}
