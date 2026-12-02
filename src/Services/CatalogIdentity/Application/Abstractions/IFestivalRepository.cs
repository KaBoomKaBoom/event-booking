using EventBooking.CatalogIdentity.Domain.Festivals;

namespace EventBooking.CatalogIdentity.Application.Abstractions;

public interface IFestivalRepository
{
    Task<Festival?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(Festival festival, CancellationToken cancellationToken);

    /// <summary>
    /// Persists a newly attached component. The Composite's <c>Items</c> collection is in-memory only
    /// (not EF-mapped), so adding an item via the domain model does not by itself create a row; the
    /// handler must call this explicitly after <see cref="Festival.AddItem"/> succeeds.
    /// </summary>
    Task AddItemAsync(Guid festivalId, Guid eventId, CancellationToken cancellationToken);
}
