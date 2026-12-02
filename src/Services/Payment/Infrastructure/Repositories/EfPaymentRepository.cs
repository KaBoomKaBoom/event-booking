using EventBooking.Payment.Application.Abstractions;
using EventBooking.Payment.Domain.Payments;
using EventBooking.Payment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Payment.Infrastructure.Repositories;

public sealed class EfPaymentRepository(PaymentDbContext dbContext) : IPaymentRepository
{
    public Task<PaymentTransaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Payments.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<PaymentTransaction?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default) =>
        dbContext.Payments.FirstOrDefaultAsync(p => p.IdempotencyKey == idempotencyKey, cancellationToken);

    public async Task AddAsync(PaymentTransaction payment, CancellationToken cancellationToken = default) =>
        await dbContext.Payments.AddAsync(payment, cancellationToken);
}

public sealed class EfRefundRepository(PaymentDbContext dbContext) : IRefundRepository
{
    public Task<Refund?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default) =>
        dbContext.Refunds.FirstOrDefaultAsync(r => r.IdempotencyKey == idempotencyKey, cancellationToken);

    public async Task AddAsync(Refund refund, CancellationToken cancellationToken = default) =>
        await dbContext.Refunds.AddAsync(refund, cancellationToken);
}

public sealed class EfReceiptRepository(PaymentDbContext dbContext) : IReceiptRepository
{
    public async Task AddAsync(Receipt receipt, CancellationToken cancellationToken = default) =>
        await dbContext.Receipts.AddAsync(receipt, cancellationToken);

    public Task<Receipt?> GetByPaymentIdAsync(Guid paymentId, CancellationToken cancellationToken = default) =>
        dbContext.Receipts.FirstOrDefaultAsync(r => r.PaymentId == paymentId, cancellationToken);
}
