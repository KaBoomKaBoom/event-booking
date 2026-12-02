using EventBooking.CatalogIdentity.Domain.Users;

namespace EventBooking.CatalogIdentity.Application.Abstractions;

public interface ISessionRepository
{
    Task<Session?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken);

    Task AddAsync(Session session, CancellationToken cancellationToken);
}
