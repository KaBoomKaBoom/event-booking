using EventBooking.Payment.Application.Abstractions;

namespace EventBooking.Payment.Infrastructure.Persistence;

public sealed class EfUnitOfWork(PaymentDbContext dbContext) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}
