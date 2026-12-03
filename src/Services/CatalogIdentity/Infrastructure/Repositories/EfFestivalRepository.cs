using EventBooking.BuildingBlocks.Contracts;
using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Domain.Events;
using EventBooking.CatalogIdentity.Domain.Festivals;
using EventBooking.CatalogIdentity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.CatalogIdentity.Infrastructure.Repositories;

/// <summary>
/// Manually reassembles the Composite aggregate: the festival row, its <see cref="FestivalItemRow"/>
/// join rows, and each referenced <see cref="Event"/> are loaded separately and wrapped as
/// <see cref="SingleEvent"/> components, since the abstract <c>EventComponent</c> list is not something
/// EF Core can map polymorphically on its own (see <see cref="CatalogDbContext"/> "Ignore(f => f.Items)").
/// </summary>
public sealed class EfFestivalRepository(CatalogDbContext dbContext) : IFestivalRepository
{
    public async Task<Festival?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var row = await dbContext.Festivals.SingleOrDefaultAsync(f => f.Id == id, cancellationToken);
        if (row is null)
        {
            return null;
        }

        var eventIds = await dbContext.FestivalItems
            .Where(i => i.FestivalId == id)
            .Select(i => i.EventId)
            .ToListAsync(cancellationToken);

        var events = await dbContext.Events
            .Include(e => e.TicketTypes)
            .Where(e => eventIds.Contains(e.Id))
            .ToListAsync(cancellationToken);

        var components = events.Select(e => (EventComponent)new SingleEvent(e)).ToList();

        return Festival.FromPersisted(row.Id, row.OwnerId, row.Title, row.CreatedAt, components);
    }

    public async Task<PagedResult<Festival>> ListPublishedAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.Festivals.Where(f =>
            dbContext.FestivalItems.Any(i => i.FestivalId == f.Id &&
                dbContext.Events.Any(e => e.Id == i.EventId && e.Status == EventStatus.Published)));

        return await PageAsync(query, page, pageSize, cancellationToken);
    }

    public async Task<PagedResult<Festival>> ListByOwnerAsync(Guid ownerId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.Festivals.Where(f => f.OwnerId == ownerId);

        return await PageAsync(query, page, pageSize, cancellationToken);
    }

    /// <summary>
    /// Pages over bare <see cref="Festival"/> rows (no children loaded - <c>Items</c> is EF-ignored),
    /// then batch-reconstructs each into a full Composite aggregate the same way <see cref="GetByIdAsync"/>
    /// does for one, to avoid an N+1 query per page row.
    /// </summary>
    private async Task<PagedResult<Festival>> PageAsync(IQueryable<Festival> baseQuery, int page, int pageSize, CancellationToken cancellationToken)
    {
        var totalCount = await baseQuery.LongCountAsync(cancellationToken);
        var rows = await baseQuery
            .OrderByDescending(f => f.CreatedAt)
            .Skip(Math.Max(0, page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        if (rows.Count == 0)
        {
            return new PagedResult<Festival>([], page, pageSize, totalCount);
        }

        var festivalIds = rows.Select(f => f.Id).ToList();
        var itemRows = await dbContext.FestivalItems
            .Where(i => festivalIds.Contains(i.FestivalId))
            .ToListAsync(cancellationToken);

        var eventIds = itemRows.Select(i => i.EventId).Distinct().ToList();
        var events = await dbContext.Events
            .Include(e => e.TicketTypes)
            .Where(e => eventIds.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, cancellationToken);

        var itemsByFestival = itemRows.ToLookup(i => i.FestivalId);
        var festivals = rows
            .Select(row => Festival.FromPersisted(
                row.Id, row.OwnerId, row.Title, row.CreatedAt,
                itemsByFestival[row.Id]
                    .Where(i => events.ContainsKey(i.EventId))
                    .Select(i => (EventComponent)new SingleEvent(events[i.EventId]))))
            .ToList();

        return new PagedResult<Festival>(festivals, page, pageSize, totalCount);
    }

    public async Task AddAsync(Festival festival, CancellationToken cancellationToken)
    {
        await dbContext.Festivals.AddAsync(festival, cancellationToken);

        foreach (var item in festival.Items)
        {
            await AddItemAsync(festival.Id, item.Id, cancellationToken);
        }
    }

    public async Task AddItemAsync(Guid festivalId, Guid eventId, CancellationToken cancellationToken) =>
        await dbContext.FestivalItems.AddAsync(new FestivalItemRow
        {
            Id = Guid.NewGuid(),
            FestivalId = festivalId,
            EventId = eventId,
        }, cancellationToken);
}
