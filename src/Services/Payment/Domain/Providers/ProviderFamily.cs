namespace EventBooking.Payment.Domain.Providers;

/// <summary>The three simulated provider families (09-payment-service.md "Provider patterns").</summary>
public enum ProviderFamily
{
    Card = 0,
    PayPal = 1,
    BankTransfer = 2,
}
