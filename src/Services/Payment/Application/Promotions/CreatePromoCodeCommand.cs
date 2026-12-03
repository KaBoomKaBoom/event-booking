namespace EventBooking.Payment.Application.Promotions;

public sealed record CreatePromoCodeCommand(
    Guid CallerId,
    string CallerRole,
    string Code,
    string DiscountType,
    decimal? PercentageValue,
    decimal? FixedAmountValue,
    string? FixedAmountCurrency,
    Guid? EventId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int MaxUses);

public sealed record CreatePromoCodeResult(Guid PromoCodeId);
