namespace EventBooking.Payment.Application.Abstractions;

public interface IPricingConfiguration
{
    decimal VatRate { get; }

    decimal ServiceFeeRate { get; }

    TimeSpan QuoteLifetime { get; }

    decimal PartialRefundRetainedFraction { get; }
}
