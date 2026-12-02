using EventBooking.Payment.Application.Abstractions;
using EventBooking.Payment.Application.Common;
using EventBooking.Payment.Domain.Payments;
using EventBooking.Payment.Domain.Providers;

namespace EventBooking.Payment.Application.Payments;

/// <summary>
/// Refunds through the original provider/method only (09-payment-service.md). Booking supplies the
/// chosen policy from event timing; this handler only executes that policy's Strategy calculation.
/// </summary>
public sealed class RefundPaymentHandler(
    IPaymentRepository paymentRepository,
    IRefundRepository refundRepository,
    IPaymentProviderFactoryResolver providerResolver,
    IPricingConfiguration pricing,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<RefundResult> HandleAsync(RefundPaymentCommand command, CancellationToken cancellationToken = default)
    {
        var existing = await refundRepository.GetByIdempotencyKeyAsync(command.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            return ToResult(existing);
        }

        var payment = await paymentRepository.GetByIdAsync(command.PaymentId, cancellationToken)
            ?? throw new ResourceNotFoundException($"Payment '{command.PaymentId}' was not found.");

        if (payment.Status != PaymentStatus.Succeeded)
        {
            throw new ConflictException("Only a succeeded payment can be refunded.");
        }

        if (!Enum.TryParse<RefundPolicyKind>(command.Policy, ignoreCase: true, out var policyKind))
        {
            throw new ValidationFailedException($"Unknown refund policy '{command.Policy}'.");
        }

        var now = clock.UtcNow;
        var policy = RefundPolicySelector.Resolve(policyKind, pricing.PartialRefundRetainedFraction);
        var refundAmount = policy.CalculateRefund(payment.Amount);

        var refund = Refund.CreatePending(payment.Id, policyKind, refundAmount, command.IdempotencyKey, now);

        if (policyKind == RefundPolicyKind.None || refundAmount.Amount == 0)
        {
            refund.MarkSucceeded("no-op", now);
        }
        else
        {
            var factory = providerResolver.Resolve(payment.ProviderFamily);
            var gateway = factory.CreateGateway();
            var refundResult = gateway.Refund(new GatewayRefundRequest(payment.ProviderReference!, refundAmount, command.IdempotencyKey));

            if (refundResult.Success)
            {
                refund.MarkSucceeded(refundResult.ProviderReference!, now);
            }
            else
            {
                refund.MarkFailed(refundResult.FailureReasonCode ?? "unknown_failure", now);
            }
        }

        await refundRepository.AddAsync(refund, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ToResult(refund);
    }

    private static RefundResult ToResult(Refund refund) => new(
        refund.Id, refund.Status == RefundStatus.Succeeded, refund.Amount.Amount, refund.Amount.Currency, refund.FailureReasonCode);
}
