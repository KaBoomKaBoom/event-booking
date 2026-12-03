using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Domain.Users;
using EventBooking.CatalogIdentity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.CatalogIdentity.Infrastructure.Repositories;

public sealed class EfUserRepository(CatalogDbContext dbContext) : IUserRepository
{
    public Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        dbContext.Users.SingleOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Users.SingleOrDefaultAsync(u => u.Id == id, cancellationToken);

    public async Task<IReadOnlyList<User>> SearchByEmailAsync(string emailSubstring, int limit, CancellationToken cancellationToken) =>
        await dbContext.Users
            .Where(u => EF.Functions.ILike(u.NormalizedEmail, $"%{emailSubstring}%"))
            .OrderBy(u => u.NormalizedEmail)
            .Take(limit)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(User user, CancellationToken cancellationToken) =>
        await dbContext.Users.AddAsync(user, cancellationToken);
}
