using EventBooking.CatalogIdentity.Domain.Users;

namespace EventBooking.CatalogIdentity.Application.Abstractions;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken);

    Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken);

    /// <summary>Reuse detection: revokes every token in the family (security specification, refresh reuse).</summary>
    Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken cancellationToken);
}
