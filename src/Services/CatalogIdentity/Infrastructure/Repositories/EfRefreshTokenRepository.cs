using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Domain.Users;
using EventBooking.CatalogIdentity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.CatalogIdentity.Infrastructure.Repositories;

public sealed class EfRefreshTokenRepository(CatalogDbContext dbContext) : IRefreshTokenRepository
{
    public Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        dbContext.RefreshTokens.SingleOrDefaultAsync(r => r.TokenHash == tokenHash, cancellationToken);

    public async Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken) =>
        await dbContext.RefreshTokens.AddAsync(refreshToken, cancellationToken);

    public async Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var family = await dbContext.RefreshTokens.Where(r => r.FamilyId == familyId).ToListAsync(cancellationToken);
        foreach (var token in family)
        {
            token.Revoke(now);
        }
    }
}
