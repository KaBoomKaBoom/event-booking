using EventBooking.BuildingBlocks.Contracts;
using EventBooking.NotificationReporting.Application.Abstractions;

namespace EventBooking.NotificationReporting.Application.Events;

/// <summary>
/// Observer subscriber (docs/full-functional-test.md #2 fix): cascades an organizer's event
/// cancellation into Booking, since Catalog never calls Booking directly and this is the one channel
/// Notification &amp; Reporting already has into it (the existing booking-owner lookup used by
/// <see cref="NotificationSendingSubscriber"/>). Isolated in its own subscriber so a failure here never
/// blocks the notification-sending or reporting subscribers for the same message - each subscriber's
/// failure is isolated by <see cref="NotificationEventPublisher"/>'s dispatch loop (CLAUDE.md "a failure
/// in one channel/subscriber is isolated").
/// </summary>
public sealed class BookingCascadeSubscriber(IBookingLookupClient bookingLookupClient) : INotificationEventSubscriber
{
    public Task HandleEventCancelledAsync(EventCancelledPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken) =>
        bookingLookupClient.CancelBookingsForEventAsync(payload.EventId, payload.Reason, correlationId, cancellationToken);
}
