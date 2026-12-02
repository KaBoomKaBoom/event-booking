using EventBooking.CatalogIdentity.Application.Abstractions;

namespace EventBooking.CatalogIdentity.Infrastructure.Persistence;

public sealed class EfUnitOfWork(CatalogDbContext dbContext) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken) => dbContext.SaveChangesAsync(cancellationToken);
}
