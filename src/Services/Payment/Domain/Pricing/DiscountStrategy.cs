using EventBooking.Payment.Domain.Common;

namespace EventBooking.Payment.Domain.Pricing;

public sealed record DiscountContext(int Quantity, bool IsEarlyBird);

/// <summary>Strategy: interchangeable discount rules selected by configuration/data (17-design-patterns.md #7).</summary>
public interface IDiscountStrategy
{
    string Name { get; }

    Money Apply(Money baseAmount, DiscountContext context);
}

public sealed class PercentageDiscountStrategy(decimal percentage) : IDiscountStrategy
{
    public string Name => "Percentage";

    public Money Apply(Money baseAmount, DiscountContext context) => new(baseAmount.Amount * (percentage / 100m), baseAmount.Currency);
}

public sealed class FixedAmountDiscountStrategy(Money amount) : IDiscountStrategy
{
    public string Name => "FixedAmount";

    public Money Apply(Money baseAmount, DiscountContext context) => new(Math.Min(baseAmount.Amount, amount.Amount), baseAmount.Currency);
}

/// <summary>Extra percentage off once the quantity threshold is met.</summary>
public sealed class BulkDiscountStrategy(int minimumQuantity, decimal percentage) : IDiscountStrategy
{
    public string Name => "Bulk";

    public Money Apply(Money baseAmount, DiscountContext context) =>
        context.Quantity >= minimumQuantity
            ? new Money(baseAmount.Amount * (percentage / 100m), baseAmount.Currency)
            : Money.Zero(baseAmount.Currency);
}
