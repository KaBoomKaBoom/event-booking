using EventBooking.BuildingBlocks.Contracts;

namespace EventBooking.NotificationReporting.Application.Events;

/// <summary>
/// Observer (17-design-patterns.md #13): independent subscribers react to the same consumed message.
/// Default (no-op) bodies mean each concrete subscriber overrides only the message types it cares
/// about — <see cref="NotificationEventPublisher"/> isolates one subscriber's failure from the others.
/// </summary>
public interface INotificationEventSubscriber
{
    Task HandleUserRegisteredAsync(UserRegisteredPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) => Task.CompletedTask;

    Task HandleEventCancelledAsync(EventCancelledPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) => Task.CompletedTask;

    Task HandleTicketIssuedAsync(TicketIssuedPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) => Task.CompletedTask;

    Task HandleBookingCancelledAsync(BookingCancelledPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) => Task.CompletedTask;

    Task HandlePaymentFailedAsync(PaymentFailedPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) => Task.CompletedTask;

    Task HandleRefundCompletedAsync(RefundCompletedPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) => Task.CompletedTask;

    Task HandleTicketScannedAsync(TicketScannedPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) => Task.CompletedTask;
}
