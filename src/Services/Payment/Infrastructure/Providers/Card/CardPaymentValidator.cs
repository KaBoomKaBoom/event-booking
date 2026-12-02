using EventBooking.Payment.Domain.Providers;

namespace EventBooking.Payment.Infrastructure.Providers.Card;

public sealed class CardPaymentValidator : IPaymentValidator
{
    public bool IsValidToken(string providerToken) =>
        !string.IsNullOrWhiteSpace(providerToken) && providerToken.StartsWith("tok_card_", StringComparison.Ordinal);
}

public sealed class CardReceiptFormatter : IReceiptFormatter
{
    public string Format(Guid paymentId, Domain.Common.Money amount, string providerReference, DateTimeOffset issuedAt) =>
        $"Card Payment Receipt\nPayment: {paymentId}\nAuthorization: {providerReference}\nAmount: {amount.Amount:F2} {amount.Currency}\nIssued: {issuedAt:O}";
}
