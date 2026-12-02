using EventBooking.Payment.Domain.Common;
using EventBooking.Payment.Domain.Promotions;

namespace EventBooking.Payment.Domain.Pricing;

public sealed record PriceCalculationContext(
    IReadOnlyCollection<QuoteLine> Lines,
    string Currency,
    bool IsEarlyBird,
    PromoCode? PromoCode,
    decimal VatRate,
    decimal ServiceFeeRate);

public sealed record PriceCalculationResult(Money RunningTotal, IReadOnlyList<PriceBreakdownLine> Breakdown);

/// <summary>Decorator target interface; each step appends one breakdown line and adjusts the running total (17-design-patterns.md #8).</summary>
public interface IPriceCalculator
{
    PriceCalculationResult Calculate(PriceCalculationContext context);
}

/// <summary>Decorator core: sums the quote lines into a subtotal. Order after this: early-bird, promo, VAT, service fee.</summary>
public sealed class BasePriceCalculator : IPriceCalculator
{
    public PriceCalculationResult Calculate(PriceCalculationContext context)
    {
        var subtotal = context.Lines.Aggregate(
            Money.Zero(context.Currency),
            (running, line) => running.Add(line.LineTotal));

        return new PriceCalculationResult(subtotal, [new PriceBreakdownLine("Subtotal", subtotal)]);
    }
}

public abstract class PriceCalculatorDecorator(IPriceCalculator inner) : IPriceCalculator
{
    public PriceCalculationResult Calculate(PriceCalculationContext context)
    {
        var innerResult = inner.Calculate(context);
        return Decorate(context, innerResult);
    }

    protected abstract PriceCalculationResult Decorate(PriceCalculationContext context, PriceCalculationResult innerResult);

    protected static PriceCalculationResult Append(PriceCalculationResult innerResult, Money delta, string label, bool isDiscount)
    {
        var total = isDiscount ? innerResult.RunningTotal.Subtract(delta) : innerResult.RunningTotal.Add(delta);
        var breakdown = new List<PriceBreakdownLine>(innerResult.Breakdown) { new(label, delta) };
        return new PriceCalculationResult(total, breakdown);
    }
}

/// <summary>10% off when the context flags the booking as placed during the early-bird window.</summary>
public sealed class EarlyBirdPriceDecorator(IPriceCalculator inner, decimal earlyBirdRate = 0.10m) : PriceCalculatorDecorator(inner)
{
    protected override PriceCalculationResult Decorate(PriceCalculationContext context, PriceCalculationResult innerResult)
    {
        if (!context.IsEarlyBird)
        {
            return innerResult;
        }

        var discount = new Money(innerResult.RunningTotal.Amount * earlyBirdRate, context.Currency);
        return Append(innerResult, discount, "Early-bird discount", isDiscount: true);
    }
}

public sealed class PromoPriceDecorator(IPriceCalculator inner) : PriceCalculatorDecorator(inner)
{
    protected override PriceCalculationResult Decorate(PriceCalculationContext context, PriceCalculationResult innerResult)
    {
        if (context.PromoCode is null)
        {
            return innerResult;
        }

        var discount = context.PromoCode.CalculateDiscount(innerResult.RunningTotal);
        return Append(innerResult, discount, $"Promo code {context.PromoCode.NormalizedCode}", isDiscount: true);
    }
}

/// <summary>Computed on the discounted taxable subtotal, before the service fee is added (per 09-payment-service.md order).</summary>
public sealed class VatPriceDecorator(IPriceCalculator inner) : PriceCalculatorDecorator(inner)
{
    protected override PriceCalculationResult Decorate(PriceCalculationContext context, PriceCalculationResult innerResult)
    {
        if (context.VatRate <= 0)
        {
            return innerResult;
        }

        var vat = new Money(innerResult.RunningTotal.Amount * context.VatRate, context.Currency);
        return Append(innerResult, vat, "VAT", isDiscount: false);
    }
}

public sealed class ServiceFeePriceDecorator(IPriceCalculator inner) : PriceCalculatorDecorator(inner)
{
    protected override PriceCalculationResult Decorate(PriceCalculationContext context, PriceCalculationResult innerResult)
    {
        if (context.ServiceFeeRate <= 0)
        {
            return innerResult;
        }

        var fee = new Money(innerResult.RunningTotal.Amount * context.ServiceFeeRate, context.Currency);
        return Append(innerResult, fee, "Service fee", isDiscount: false);
    }
}
