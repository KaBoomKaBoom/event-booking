using System.Net;
using EventBooking.Booking.Application.Abstractions;
using EventBooking.Booking.Application.Common;
using EventBooking.Booking.Domain.Bookings;

namespace EventBooking.Booking.Application.Bookings.Saga;

/// <summary>Saga step 4 (08-booking-service.md): obtain the Payment quote. Nothing is persisted yet, so Undo is a no-op.</summary>
public sealed class QuoteCommand(
    BookingOrder booking, IPaymentClient paymentClient, bool isEarlyBird, string? promoCode) : IBookingSagaCommand
{
    public PaymentQuoteResult? Result { get; private set; }

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var lines = booking.Items
            .Select(i => new PaymentQuoteLineRequest(i.TicketTypeId, i.Quantity, i.UnitPrice.Amount))
            .ToList();

        // Payment's Quote model assumes one currency per quote (CLAUDE.md "Money uses decimal(18,2)
        // and an explicit currency code"); derive it from the booking's own items instead of a
        // caller-supplied default, since each item already carries the real ticket-type currency.
        var currencies = booking.Items.Select(i => i.UnitPrice.Currency).Distinct().ToList();
        if (currencies.Count != 1)
        {
            throw new ConflictException(
                $"Booking {booking.Id} has ticket types in multiple currencies ({string.Join(", ", currencies)}); cannot produce a single quote.");
        }

        var currency = currencies[0];

        try
        {
            Result = await paymentClient.QuoteAsync(
                new PaymentQuoteRequest(booking.Id, booking.UserId, booking.EventId, currency, lines, promoCode, isEarlyBird),
                cancellationToken);
        }
        catch (HttpRequestException ex) when (ex.StatusCode is >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError)
        {
            // Defect fix (docs/full-functional-test.md #3): a 4xx from Payment (e.g. a promo code that
            // became invalid between reservation and payment) is a permanent validation failure, not a
            // transient dependency outage - do not mask it as DependencyUnavailableException, which
            // would make the booking look merely "unavailable" instead of genuinely unpayable.
            throw new ValidationFailedException($"Payment rejected this quote request: {ex.Message}");
        }
        catch (Exception ex)
        {
            throw new DependencyUnavailableException($"Payment quote is unavailable: {ex.Message}");
        }
    }

    public Task UndoAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
