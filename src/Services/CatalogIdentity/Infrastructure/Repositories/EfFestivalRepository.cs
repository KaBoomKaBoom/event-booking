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
