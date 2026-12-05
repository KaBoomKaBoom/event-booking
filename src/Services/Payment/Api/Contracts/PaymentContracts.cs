namespace EventBooking.Payment.Api.Contracts;

public sealed record QuoteLineRequest(Guid TicketTypeId, int Quantity, decimal UnitPrice);

public sealed record QuoteRequest(
    Guid BookingId, Guid UserId, Guid EventId, string Currency, List<QuoteLineRequest> Lines,
    string? PromoCode, bool IsEarlyBird);

public sealed record BreakdownLineResponse(string Label, decimal Amount);

public sealed record QuoteResponse(
    Guid QuoteId, Guid BookingId, List<BreakdownLineResponse> Breakdown, decimal Total, string Currency, DateTimeOffset ExpiresAt);

public sealed record CreatePaymentRequest(Guid BookingId, Guid UserId, Guid QuoteId, string ProviderFamily, string ProviderToken, string IdempotencyKey);

public sealed record PaymentResponse(Guid PaymentId, bool Success, string? ProviderReference, string? FailureReasonCode, decimal Amount, string Currency);

public sealed record RefundRequest(string Policy, string IdempotencyKey);

public sealed record RefundResponse(Guid RefundId, bool Success, decimal Amount, string Currency, string? FailureReasonCode);

public sealed record ValidatePromoCodeRequest(string Code, Guid EventId);

public sealed record ValidatePromoCodeResponse(bool Valid);

public sealed record PaymentMethodResponse(string Family, string DisplayName);

public sealed record CreatePromoCodeRequest(
    string Code, string DiscountType, decimal? PercentageValue, decimal? FixedAmountValue,
    string? FixedAmountCurrency, Guid? EventId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int MaxUses);

public sealed record PromoCodeIdResponse(Guid PromoCodeId);

public sealed record PromoCodeResponse(
    Guid PromoCodeId, string Code, string DiscountType, decimal? PercentageValue, decimal? FixedAmountValue,
    string? FixedAmountCurrency, Guid? EventId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, bool Active,
    int MaxUses, int ConsumedUses);
