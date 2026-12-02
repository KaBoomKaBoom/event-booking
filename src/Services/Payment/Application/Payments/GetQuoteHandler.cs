using EventBooking.Payment.Application.Abstractions;
using EventBooking.Payment.Application.Common;
using EventBooking.Payment.Domain.Pricing;
using EventBooking.Payment.Domain.Promotions;

namespace EventBooking.Payment.Application.Payments;

/// <summary>
/// Composes the Decorator price-calculator chain (early-bird -> promo -> VAT -> service fee, per
/// 09-payment-service.md's proposed pricing order) and persists the resulting Quote.
/// </summary>
public sealed class GetQuoteHandler(
    IQuoteRepository quoteRepository,
    IPromoCodeRepository promoCodeRepository,
    IPromoUsageRepository promoUsageRepository,
    IPricingConfiguration pricing,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<QuoteResult> HandleAsync(GetQuoteCommand command, CancellationToken cancellationToken = default)
    {
        if (command.Lines.Count == 0)
        {
            throw new ValidationFailedException("A quote requires at least one line.");
        }

        PromoCode? promoCode = null;
        if (!string.IsNullOrWhiteSpace(command.PromoCode))
        {
            promoCode = await promoCodeRepository.GetByNormalizedCodeAsync(command.PromoCode.Trim().ToUpperInvariant(), cancellationToken);
            if (promoCode is null || !promoCode.IsValidFor(command.EventId, command.At))
            {
                throw new ValidationFailedException("Promo code is invalid, expired, or not applicable to this event.");
            }

            var existingUsage = await promoUsageRepository.GetByPromoAndBookingAsync(promoCode.Id, command.BookingId, cancellationToken);
            if (existingUsage is null)
            {
                promoCode.ReserveUsage(promoCode.Version);
                await promoUsageRepository.AddAsync(PromoUsage.Create(promoCode.Id, command.BookingId, clock.UtcNow), cancellationToken);
            }
        }

        var lines = command.Lines
            .Select(l => new QuoteLine(l.TicketTypeId, l.Quantity, new Domain.Common.Money(l.UnitPrice, command.Currency)))
            .ToList();

        IPriceCalculator calculator = new BasePriceCalculator();
        calculator = new EarlyBirdPriceDecorator(calculator);
        calculator = new PromoPriceDecorator(calculator);
        calculator = new VatPriceDecorator(calculator);
        calculator = new ServiceFeePriceDecorator(calculator);

        var context = new PriceCalculationContext(lines, command.Currency, command.IsEarlyBird, promoCode, pricing.VatRate, pricing.ServiceFeeRate);
        var priced = calculator.Calculate(context);

        var quote = Quote.Create(
            command.BookingId, command.UserId, command.EventId, command.Currency, promoCode?.Id,
            lines, priced.Breakdown, priced.RunningTotal, clock.UtcNow, pricing.QuoteLifetime);

        await quoteRepository.AddAsync(quote, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new QuoteResult(
            quote.Id, quote.BookingId,
            priced.Breakdown.Select(b => new BreakdownLineResult(b.Label, b.Amount.Amount)).ToList(),
            priced.RunningTotal.Amount, command.Currency, quote.ExpiresAt);
    }
}
