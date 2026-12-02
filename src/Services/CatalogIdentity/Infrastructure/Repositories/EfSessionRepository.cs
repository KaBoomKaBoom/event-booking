using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Domain.Users;
using EventBooking.CatalogIdentity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.CatalogIdentity.Infrastructure.Repositories;

public sealed class EfSessionRepository(CatalogDbContext dbContext) : ISessionRepository
{
    public Task<Session?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        dbContext.Sessions.SingleOrDefaultAsync(s => s.TokenHash == tokenHash, cancellationToken);

    public async Task AddAsync(Session session, CancellationToken cancellationToken) =>
        await dbContext.Sessions.AddAsync(session, cancellationToken);
}
