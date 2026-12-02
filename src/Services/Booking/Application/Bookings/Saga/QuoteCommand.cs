using EventBooking.Booking.Application.Abstractions;
using EventBooking.Booking.Application.Common;
using EventBooking.Booking.Domain.Bookings;

namespace EventBooking.Booking.Application.Bookings.Saga;

/// <summary>Saga step 4 (08-booking-service.md): obtain the Payment quote. Nothing is persisted yet, so Undo is a no-op.</summary>
public sealed class QuoteCommand(
    BookingOrder booking, IPaymentClient paymentClient, string currency, bool isEarlyBird, string? promoCode) : IBookingSagaCommand
{
    public PaymentQuoteResult? Result { get; private set; }

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var lines = booking.Items
            .Select(i => new PaymentQuoteLineRequest(i.TicketTypeId, i.Quantity, i.UnitPrice.Amount))
            .ToList();

        try
        {
            Result = await paymentClient.QuoteAsync(
                new PaymentQuoteRequest(booking.Id, booking.UserId, booking.EventId, currency, lines, promoCode, isEarlyBird),
                cancellationToken);
        }
        catch (Exception ex)
        {
            throw new DependencyUnavailableException($"Payment quote is unavailable: {ex.Message}");
        }
    }

    public Task UndoAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
