using EventBooking.Payment.Domain.Common;

namespace EventBooking.Payment.Domain.Payments;

/// <summary>
/// Strategy: Booking decides WHICH policy applies from event timing; Payment only executes the chosen
/// one's amount calculation (16-open-questions-and-assumptions.md "Refund policy ownership").
/// </summary>
public interface IRefundPolicy
{
    RefundPolicyKind Kind { get; }

    Money CalculateRefund(Money originalAmount);
}

public sealed class FullRefundPolicy : IRefundPolicy
{
    public RefundPolicyKind Kind => RefundPolicyKind.Full;

    public Money CalculateRefund(Money originalAmount) => originalAmount;
}

public sealed class PartialRefundPolicy(decimal retainedFraction) : IRefundPolicy
{
    public RefundPolicyKind Kind => RefundPolicyKind.Partial;

    public Money CalculateRefund(Money originalAmount) => new(originalAmount.Amount * (1 - retainedFraction), originalAmount.Currency);
}

public sealed class NoRefundPolicy : IRefundPolicy
{
    public RefundPolicyKind Kind => RefundPolicyKind.None;

    public Money CalculateRefund(Money originalAmount) => Money.Zero(originalAmount.Currency);
}

public static class RefundPolicySelector
{
    public static IRefundPolicy Resolve(RefundPolicyKind kind, decimal partialRetainedFraction) => kind switch
    {
        RefundPolicyKind.Full => new FullRefundPolicy(),
        RefundPolicyKind.Partial => new PartialRefundPolicy(partialRetainedFraction),
        RefundPolicyKind.None => new NoRefundPolicy(),
        _ => throw new DomainValidationException($"Unknown refund policy kind '{kind}'."),
    };
}
