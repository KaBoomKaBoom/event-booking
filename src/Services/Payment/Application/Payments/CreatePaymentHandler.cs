using EventBooking.Payment.Application.Abstractions;
using EventBooking.Payment.Application.Common;
using EventBooking.Payment.Domain.Payments;
using EventBooking.Payment.Domain.Providers;

namespace EventBooking.Payment.Application.Payments;

/// <summary>
/// Executes one simulated provider charge through the Abstract-Factory-selected Adapter gateway.
/// Repeated calls with the same idempotency key return the original result without a second
/// provider operation (09-payment-service.md "Data and reliability").
/// </summary>
public sealed class CreatePaymentHandler(
    IPaymentRepository paymentRepository,
    IReceiptRepository receiptRepository,
    IQuoteRepository quoteRepository,
    IPaymentProviderFactoryResolver providerResolver,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<PaymentResult> HandleAsync(CreatePaymentCommand command, CancellationToken cancellationToken = default)
    {
        var existing = await paymentRepository.GetByIdempotencyKeyAsync(command.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            return ToResult(existing);
        }

        var quote = await quoteRepository.GetByIdAsync(command.QuoteId, cancellationToken)
            ?? throw new ResourceNotFoundException($"Quote '{command.QuoteId}' was not found.");

        var now = clock.UtcNow;
        if (quote.IsExpired(now))
        {
            throw new ConflictException("The quote has expired; request a new quote.");
        }

        if (!Enum.TryParse<ProviderFamily>(command.ProviderFamily, ignoreCase: true, out var family))
        {
            throw new ValidationFailedException($"Unknown provider family '{command.ProviderFamily}'.");
        }

        var factory = providerResolver.Resolve(family);
        var validator = factory.CreateValidator();
        if (!validator.IsValidToken(command.ProviderToken))
        {
            throw new ValidationFailedException("The provider token is not a valid simulated token for this provider family.");
        }

        var payment = PaymentTransaction.CreatePending(command.BookingId, command.UserId, command.QuoteId, family, quote.Total, command.IdempotencyKey, now);

        var gateway = factory.CreateGateway();
        var chargeResult = gateway.Charge(new GatewayChargeRequest(command.ProviderToken, quote.Total, command.IdempotencyKey));

        if (chargeResult.Success)
        {
            payment.MarkSucceeded(chargeResult.ProviderReference!, now);
            var formatter = factory.CreateReceiptFormatter();
            var formatted = formatter.Format(payment.Id, quote.Total, chargeResult.ProviderReference!, now);
            var receipt = Receipt.Create(payment.Id, $"RCPT-{payment.Id:N}"[..16].ToUpperInvariant(), quote.Total, formatted, now);
            await receiptRepository.AddAsync(receipt, cancellationToken);
        }
        else
        {
            payment.MarkFailed(chargeResult.FailureReasonCode ?? "unknown_failure", now);
        }

        await paymentRepository.AddAsync(payment, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ToResult(payment);
    }

    private static PaymentResult ToResult(PaymentTransaction payment) => new(
        payment.Id, payment.Status == PaymentStatus.Succeeded, payment.ProviderReference, payment.FailureReasonCode,
        payment.Amount.Amount, payment.Amount.Currency);
}
