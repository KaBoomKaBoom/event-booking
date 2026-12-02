using EventBooking.Payment.Domain.Common;

namespace EventBooking.Payment.Domain.Payments;

/// <summary>Idempotent refund against the original payment/method (09-payment-service.md).</summary>
public sealed class Refund
{
    public Guid Id { get; private init; }
    public Guid PaymentId { get; private init; }
    public RefundPolicyKind Policy { get; private init; }
    public Money Amount { get; private init; }
    public string IdempotencyKey { get; private init; } = null!;
    public RefundStatus Status { get; private set; }
    public string? ProviderReference { get; private set; }
    public string? FailureReasonCode { get; private set; }
    public DateTimeOffset CreatedAt { get; private init; }
    public DateTimeOffset? CompletedAt { get; private set; }

    private Refund() { }

    public static Refund CreatePending(Guid paymentId, RefundPolicyKind policy, Money amount, string idempotencyKey, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            throw new DomainValidationException("An idempotency key is required for a refund command.");
        }

        return new Refund
        {
            Id = Guid.NewGuid(),
            PaymentId = paymentId,
            Policy = policy,
            Amount = amount,
            IdempotencyKey = idempotencyKey,
            Status = RefundStatus.Pending,
            CreatedAt = now,
        };
    }

    public void MarkSucceeded(string providerReference, DateTimeOffset now)
    {
        if (Status != RefundStatus.Pending)
        {
            throw new InvalidStateTransitionException("Only a Pending refund can succeed.");
        }

        Status = RefundStatus.Succeeded;
        ProviderReference = providerReference;
        CompletedAt = now;
    }

    public void MarkFailed(string reasonCode, DateTimeOffset now)
    {
        if (Status != RefundStatus.Pending)
        {
            throw new InvalidStateTransitionException("Only a Pending refund can fail.");
        }

        Status = RefundStatus.Failed;
        FailureReasonCode = reasonCode;
        CompletedAt = now;
    }
}
