using EventBooking.Payment.Domain.Providers;

namespace EventBooking.Payment.Infrastructure.Providers.PayPal;

public sealed class PayPalPaymentValidator : IPaymentValidator
{
    public bool IsValidToken(string providerToken) =>
        !string.IsNullOrWhiteSpace(providerToken) && providerToken.StartsWith("tok_paypal_", StringComparison.Ordinal);
}

public sealed class PayPalReceiptFormatter : IReceiptFormatter
{
    public string Format(Guid paymentId, Domain.Common.Money amount, string providerReference, DateTimeOffset issuedAt) =>
        $"PayPal Payment Receipt\nPayment: {paymentId}\nOrder: {providerReference}\nAmount: {amount.Amount:F2} {amount.Currency}\nIssued: {issuedAt:O}";
}
