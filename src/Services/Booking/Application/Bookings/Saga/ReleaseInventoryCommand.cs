using EventBooking.BuildingBlocks.Contracts;
using EventBooking.Booking.Application.Abstractions;
using EventBooking.Booking.Domain.Bookings;
using EventBooking.Booking.Domain.Inventory;

namespace EventBooking.Booking.Application.Bookings.Saga;

/// <summary>Saga step 8 (08-booking-service.md): on payment failure, release held inventory and enqueue PaymentFailed.</summary>
public sealed class ReleaseInventoryCommand(
    BookingOrder booking,
    Guid? paymentId,
    string reasonCode,
    IReadOnlyDictionary<Guid, InventoryBucket> bucketsByTicketType,
    INotificationOutboxWriter outboxWriter,
    IClock clock,
    Guid correlationId) : IBookingSagaCommand
{
    public Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        foreach (var item in booking.Items)
        {
            bucketsByTicketType[item.TicketTypeId].ReleaseHeld(item.Quantity);
        }

        booking.MarkPaymentFailed();

        outboxWriter.Enqueue(
            NotificationMessageTypes.PaymentFailed,
            1,
            new PaymentFailedPayload(booking.Id, paymentId ?? Guid.Empty, reasonCode, now),
            correlationId,
            idempotencyKey: $"payment-failed:{booking.Id}:{correlationId}");

        return Task.CompletedTask;
    }

    public Task UndoAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
