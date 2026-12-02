using EventBooking.Payment.Domain.Common;
using EventBooking.Payment.Domain.Providers;

namespace EventBooking.Payment.Domain.Payments;

/// <summary>
/// An idempotent payment attempt (09-payment-service.md "Payment lifecycle"). Never stores real card
/// data; <see cref="ProviderToken"/> is a simulated token/test value only.
/// </summary>
public sealed class PaymentTransaction
{
    public Guid Id { get; private init; }
    public Guid BookingId { get; private init; }
    public Guid UserId { get; private init; }
    public Guid QuoteId { get; private init; }
    public ProviderFamily ProviderFamily { get; private init; }
    public Money Amount { get; private init; }
    public string IdempotencyKey { get; private init; } = null!;
    public PaymentStatus Status { get; private set; }
    public string? ProviderReference { get; private set; }
    public string? FailureReasonCode { get; private set; }
    public DateTimeOffset CreatedAt { get; private init; }
    public DateTimeOffset? CompletedAt { get; private set; }

    private PaymentTransaction() { }

    public static PaymentTransaction CreatePending(
        Guid bookingId, Guid userId, Guid quoteId, ProviderFamily providerFamily, Money amount, string idempotencyKey, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            throw new DomainValidationException("An idempotency key is required for a payment command.");
        }

        return new PaymentTransaction
        {
            Id = Guid.NewGuid(),
            BookingId = bookingId,
            UserId = userId,
            QuoteId = quoteId,
            ProviderFamily = providerFamily,
            Amount = amount,
            IdempotencyKey = idempotencyKey,
            Status = PaymentStatus.Pending,
            CreatedAt = now,
        };
    }

    public void MarkSucceeded(string providerReference, DateTimeOffset now)
    {
        if (Status != PaymentStatus.Pending)
        {
            throw new InvalidStateTransitionException("Only a Pending payment can succeed.");
        }

        Status = PaymentStatus.Succeeded;
        ProviderReference = providerReference;
        CompletedAt = now;
    }

    public void MarkFailed(string reasonCode, DateTimeOffset now)
    {
        if (Status != PaymentStatus.Pending)
        {
            throw new InvalidStateTransitionException("Only a Pending payment can fail.");
        }

        Status = PaymentStatus.Failed;
        FailureReasonCode = reasonCode;
        CompletedAt = now;
    }
}
