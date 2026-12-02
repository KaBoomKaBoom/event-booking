using EventBooking.Payment.Domain.Common;

namespace EventBooking.Payment.Domain.Payments;

/// <summary>Immutable snapshot produced once a payment succeeds (Abstract Factory's <c>IReceiptFormatter</c> output).</summary>
public sealed class Receipt
{
    public Guid Id { get; private init; }
    public Guid PaymentId { get; private init; }
    public string ReceiptNumber { get; private init; } = null!;
    public Money Amount { get; private init; }
    public string FormattedLines { get; private init; } = null!;
    public DateTimeOffset IssuedAt { get; private init; }

    private Receipt() { }

    public static Receipt Create(Guid paymentId, string receiptNumber, Money amount, string formattedLines, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        PaymentId = paymentId,
        ReceiptNumber = receiptNumber,
        Amount = amount,
        FormattedLines = formattedLines,
        IssuedAt = now,
    };
}
