using EventBooking.BuildingBlocks.Contracts;
using EventBooking.Booking.Application.Abstractions;
using EventBooking.Booking.Domain.Bookings;
using EventBooking.Booking.Domain.Inventory;

namespace EventBooking.Booking.Application.Bookings.Saga;

/// <summary>Saga step 7 (08-booking-service.md): Paid -> Issued, unique QR tickets, TicketIssued notification per ticket.</summary>
public sealed class IssueTicketsCommand(
    BookingOrder booking,
    Guid paymentId,
    IReadOnlyDictionary<Guid, InventoryBucket> bucketsByTicketType,
    IQrCodeGenerator qrCodeGenerator,
    INotificationOutboxWriter outboxWriter,
    IClock clock,
    Guid correlationId) : IBookingSagaCommand
{
    public Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        booking.MarkPaid(paymentId);
        booking.IssueTickets(qrCodeGenerator.NewCode, now);

        foreach (var item in booking.Items)
        {
            bucketsByTicketType[item.TicketTypeId].ConfirmHold(item.Quantity);
        }

        foreach (var ticket in booking.Tickets)
        {
            outboxWriter.Enqueue(
                NotificationMessageTypes.TicketIssued,
                1,
                new TicketIssuedPayload(booking.Id, booking.EventId, ticket.Id, ticket.QrCode, ticket.TicketTypeId),
                correlationId,
                idempotencyKey: $"ticket-issued:{ticket.Id}");
        }

        return Task.CompletedTask;
    }

    public Task UndoAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
