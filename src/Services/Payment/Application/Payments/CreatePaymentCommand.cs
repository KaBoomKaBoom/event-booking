namespace EventBooking.Payment.Application.Payments;

public sealed record CreatePaymentCommand(
    Guid BookingId, Guid UserId, Guid QuoteId, string ProviderFamily, string ProviderToken, string IdempotencyKey);
