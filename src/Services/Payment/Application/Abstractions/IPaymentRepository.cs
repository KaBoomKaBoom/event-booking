using EventBooking.Payment.Domain.Payments;

namespace EventBooking.Payment.Application.Abstractions;

public interface IPaymentRepository
{
    Task<PaymentTransaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PaymentTransaction?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default);

    Task AddAsync(PaymentTransaction payment, CancellationToken cancellationToken = default);
}

public interface IRefundRepository
{
    Task<Refund?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default);

    Task AddAsync(Refund refund, CancellationToken cancellationToken = default);
}

public interface IReceiptRepository
{
    Task AddAsync(Receipt receipt, CancellationToken cancellationToken = default);

    Task<Receipt?> GetByPaymentIdAsync(Guid paymentId, CancellationToken cancellationToken = default);
}
