using EventBooking.Payment.Domain.Providers;

namespace EventBooking.Payment.Infrastructure.Providers.BankTransfer;

public sealed class BankTransferPaymentValidator : IPaymentValidator
{
    public bool IsValidToken(string providerToken) =>
        !string.IsNullOrWhiteSpace(providerToken) && providerToken.StartsWith("tok_bank_", StringComparison.Ordinal);
}

public sealed class BankTransferReceiptFormatter : IReceiptFormatter
{
    public string Format(Guid paymentId, Domain.Common.Money amount, string providerReference, DateTimeOffset issuedAt) =>
        $"Bank Transfer Receipt\nPayment: {paymentId}\nReference: {providerReference}\nAmount: {amount.Amount:F2} {amount.Currency}\nIssued: {issuedAt:O}";
}
