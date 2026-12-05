namespace EventBooking.Booking.Application.Abstractions;

public sealed record PaymentQuoteLineRequest(Guid TicketTypeId, int Quantity, decimal UnitPrice);

public sealed record PaymentQuoteRequest(
    Guid BookingId, Guid UserId, Guid EventId, string Currency, IReadOnlyList<PaymentQuoteLineRequest> Lines, string? PromoCode, bool IsEarlyBird);

public sealed record PaymentQuoteResult(Guid QuoteId, decimal Total, string Currency, DateTimeOffset ExpiresAt);

public sealed record PaymentChargeRequest(Guid BookingId, Guid UserId, Guid QuoteId, string ProviderFamily, string ProviderToken, string IdempotencyKey);

public sealed record PaymentChargeResult(Guid PaymentId, bool Success, string? FailureReasonCode);

public sealed record PaymentRefundResult(Guid RefundId, bool Success, decimal Amount, string Currency);

/// <summary>Protected internal REST client to Payment (CLAUDE.md "Booking saga rules"): quote, pay, refund.</summary>
public interface IPaymentClient
{
    Task<PaymentQuoteResult> QuoteAsync(PaymentQuoteRequest request, CancellationToken cancellationToken);

    Task<PaymentChargeResult> ChargeAsync(PaymentChargeRequest request, CancellationToken cancellationToken);

    Task<PaymentRefundResult> RefundAsync(Guid paymentId, string policy, string idempotencyKey, CancellationToken cancellationToken);

    /// <summary>Checked at reservation time (docs/full-functional-test.md #3 fix) so a nonexistent or
    /// exhausted promo code is rejected before a Reserved booking is created, instead of only at quote time.</summary>
    Task<bool> ValidatePromoCodeAsync(string code, Guid eventId, CancellationToken cancellationToken);
}
