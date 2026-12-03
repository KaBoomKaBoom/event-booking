using EventBooking.CatalogIdentity.Domain.Users;

namespace EventBooking.CatalogIdentity.Application.Abstractions;

public interface IUserRepository
{
    Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken);

    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Case-insensitive substring match on <see cref="User.NormalizedEmail"/>, capped at <paramref name="limit"/> results - an admin lookup, never an unbounded listing.</summary>
    Task<IReadOnlyList<User>> SearchByEmailAsync(string emailSubstring, int limit, CancellationToken cancellationToken);

    Task AddAsync(User user, CancellationToken cancellationToken);
}
