using EventBooking.Booking.Application.Abstractions;
using EventBooking.Booking.Application.Common;
using EventBooking.Booking.Domain.Bookings;

namespace EventBooking.Booking.Application.Bookings.Saga;

/// <summary>Saga step 5 (08-booking-service.md): pay with an idempotency key. The result (success or decline) is a normal outcome, not an exception.</summary>
public sealed class ChargeCommand(
    BookingOrder booking, IPaymentClient paymentClient, Guid quoteId, string providerFamily, string providerToken, string idempotencyKey)
    : IBookingSagaCommand
{
    public PaymentChargeResult? Result { get; private set; }

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        try
        {
            Result = await paymentClient.ChargeAsync(
                new PaymentChargeRequest(booking.Id, booking.UserId, quoteId, providerFamily, providerToken, idempotencyKey),
                cancellationToken);
        }
        catch (Exception ex)
        {
            throw new DependencyUnavailableException($"Payment charge is unavailable: {ex.Message}");
        }
    }

    public Task UndoAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
