namespace EventBooking.Payment.Application.Payments;

public sealed record GetQuoteCommand(
    Guid BookingId,
    Guid UserId,
    Guid EventId,
    string Currency,
    IReadOnlyList<QuoteLineInput> Lines,
    string? PromoCode,
    bool IsEarlyBird,
    DateTimeOffset At);
