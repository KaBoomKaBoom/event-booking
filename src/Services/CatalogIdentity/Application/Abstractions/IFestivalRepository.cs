using EventBooking.BuildingBlocks.Contracts;
using EventBooking.CatalogIdentity.Domain.Festivals;

namespace EventBooking.CatalogIdentity.Application.Abstractions;

public interface IFestivalRepository
{
    Task<Festival?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Festivals with at least one Published child event, newest first (public browse).</summary>
    Task<PagedResult<Festival>> ListPublishedAsync(int page, int pageSize, CancellationToken cancellationToken);

    /// <summary>All festivals owned by the caller, any status, newest first ("mine").</summary>
    Task<PagedResult<Festival>> ListByOwnerAsync(Guid ownerId, int page, int pageSize, CancellationToken cancellationToken);

    Task AddAsync(Festival festival, CancellationToken cancellationToken);

    /// <summary>
    /// Persists a newly attached component. The Composite's <c>Items</c> collection is in-memory only
    /// (not EF-mapped), so adding an item via the domain model does not by itself create a row; the
    /// handler must call this explicitly after <see cref="Festival.AddItem"/> succeeds.
    /// </summary>
    Task AddItemAsync(Guid festivalId, Guid eventId, CancellationToken cancellationToken);
}
