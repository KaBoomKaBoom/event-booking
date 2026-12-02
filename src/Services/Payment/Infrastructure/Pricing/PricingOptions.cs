namespace EventBooking.Payment.Infrastructure.Pricing;

public sealed class PricingOptions
{
    public const string SectionName = "Pricing";

    public decimal VatRate { get; set; }
    public decimal ServiceFeeRate { get; set; }
    public string Currency { get; set; } = "EUR";
    public int QuoteLifetimeMinutes { get; set; } = 15;
    public decimal PartialRefundRetainedFraction { get; set; } = 0.25m;
}
