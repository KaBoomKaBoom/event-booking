using EventBooking.Payment.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace EventBooking.Payment.Infrastructure.Pricing;

public sealed class PricingConfiguration(IOptions<PricingOptions> options) : IPricingConfiguration
{
    public decimal VatRate => options.Value.VatRate;
    public decimal ServiceFeeRate => options.Value.ServiceFeeRate;
    public TimeSpan QuoteLifetime => TimeSpan.FromMinutes(options.Value.QuoteLifetimeMinutes);
    public decimal PartialRefundRetainedFraction => options.Value.PartialRefundRetainedFraction;
}
