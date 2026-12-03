namespace EventBooking.Payment.Application.Promotions;

public sealed record ListPromoCodesQuery(Guid CallerId, string CallerRole, Guid EventId);

public sealed record PromoCodeSummary(
    Guid PromoCodeId,
    string Code,
    string DiscountType,
    decimal? PercentageValue,
    decimal? FixedAmountValue,
    string? FixedAmountCurrency,
    Guid? EventId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    bool Active,
    int MaxUses,
    int ConsumedUses);
