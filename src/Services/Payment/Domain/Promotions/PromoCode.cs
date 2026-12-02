using EventBooking.Payment.Domain.Common;

namespace EventBooking.Payment.Domain.Promotions;

/// <summary>
/// Percentage or fixed-amount discount code, optionally scoped to one event (09-payment-service.md
/// "Pricing decisions"). Usage is reserved atomically with a version token so concurrent quotes cannot
/// both claim the last remaining use.
/// </summary>
public sealed class PromoCode
{
    public Guid Id { get; private init; }
    public string NormalizedCode { get; private init; } = null!;
    public PromoDiscountType DiscountType { get; private init; }
    public decimal? PercentageValue { get; private init; }
    public Money? FixedAmountValue { get; private init; }
    public Guid? EventId { get; private init; }
    public DateTimeOffset StartsAt { get; private init; }
    public DateTimeOffset EndsAt { get; private init; }
    public bool Active { get; private set; }
    public int MaxUses { get; private init; }
    public int ConsumedUses { get; private set; }
    public int Version { get; private set; }

    private PromoCode() { }

    public static PromoCode CreatePercentage(string code, decimal percentageValue, Guid? eventId, DateTimeOffset startsAt, DateTimeOffset endsAt, int maxUses)
    {
        Validate(code, startsAt, endsAt, maxUses);
        if (percentageValue is <= 0 or > 100)
        {
            throw new Common.DomainValidationException("Percentage discount must be between 0 and 100.");
        }

        return new PromoCode
        {
            Id = Guid.NewGuid(),
            NormalizedCode = code.Trim().ToUpperInvariant(),
            DiscountType = PromoDiscountType.Percentage,
            PercentageValue = percentageValue,
            EventId = eventId,
            StartsAt = startsAt,
            EndsAt = endsAt,
            Active = true,
            MaxUses = maxUses,
        };
    }

    public static PromoCode CreateFixedAmount(string code, Money fixedAmount, Guid? eventId, DateTimeOffset startsAt, DateTimeOffset endsAt, int maxUses)
    {
        Validate(code, startsAt, endsAt, maxUses);
        return new PromoCode
        {
            Id = Guid.NewGuid(),
            NormalizedCode = code.Trim().ToUpperInvariant(),
            DiscountType = PromoDiscountType.FixedAmount,
            FixedAmountValue = fixedAmount,
            EventId = eventId,
            StartsAt = startsAt,
            EndsAt = endsAt,
            Active = true,
            MaxUses = maxUses,
        };
    }

    private static void Validate(string code, DateTimeOffset startsAt, DateTimeOffset endsAt, int maxUses)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new Common.DomainValidationException("Promo code is required.");
        }

        if (endsAt <= startsAt)
        {
            throw new Common.DomainValidationException("Promo code end must be after start.");
        }

        if (maxUses <= 0)
        {
            throw new Common.DomainValidationException("Promo code max uses must be positive.");
        }
    }

    public bool IsValidFor(Guid? eventId, DateTimeOffset now) =>
        Active
        && now >= StartsAt
        && now <= EndsAt
        && ConsumedUses < MaxUses
        && (EventId is null || EventId == eventId);

    /// <summary>Optimistic reservation: throws if another concurrent reservation already exhausted the remaining uses.</summary>
    public void ReserveUsage(int expectedVersion)
    {
        if (expectedVersion != Version)
        {
            throw new Common.DomainValidationException("Promo code usage was updated concurrently; retry the quote.");
        }

        if (ConsumedUses >= MaxUses)
        {
            throw new Common.DomainValidationException("Promo code has no remaining uses.");
        }

        ConsumedUses++;
        Version++;
    }

    public void ReleaseUsage()
    {
        if (ConsumedUses > 0)
        {
            ConsumedUses--;
            Version++;
        }
    }

    /// <summary>Discount amount on the given base, before any other pricing step (Strategy pattern participant).</summary>
    public Money CalculateDiscount(Money baseAmount) => DiscountType switch
    {
        PromoDiscountType.Percentage => new Money(baseAmount.Amount * (PercentageValue!.Value / 100m), baseAmount.Currency),
        PromoDiscountType.FixedAmount => new Money(Math.Min(baseAmount.Amount, FixedAmountValue!.Value.Amount), baseAmount.Currency),
        _ => Money.Zero(baseAmount.Currency),
    };
}
