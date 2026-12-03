using EventBooking.BuildingBlocks.Contracts;
using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Application.Common;
using EventBooking.CatalogIdentity.Application.Events.Dtos;
using EventBooking.CatalogIdentity.Domain.Events;
using EventBooking.CatalogIdentity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.CatalogIdentity.Infrastructure.Repositories;

/// <summary>Base EF Core adapter. Wrapped by <see cref="EventBooking.CatalogIdentity.Infrastructure.Caching.CachingEventRepositoryProxy"/> and <see cref="EventBooking.CatalogIdentity.Infrastructure.Repositories.AuthorizingEventRepositoryProxy"/> at the composition root.</summary>
public sealed class EfEventRepository(CatalogDbContext dbContext) : IEventRepository
{
    public Task<Event?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Events.Include(e => e.TicketTypes).SingleOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<Event> GetForOwnerAsync(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        var @event = await GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException("Event not found.");
        if (!@event.IsOwnedBy(ownerId))
        {
            throw new ForbiddenException("You do not own this event.");
        }

        return @event;
    }

    public Task<Event?> GetPublishedByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Events.Include(e => e.TicketTypes)
            .SingleOrDefaultAsync(e => e.Id == id && e.Status == EventStatus.Published, cancellationToken);

    public async Task<PagedResult<Event>> SearchPublishedAsync(EventSearchCriteria criteria, CancellationToken cancellationToken)
    {
        var query = dbContext.Events.Include(e => e.TicketTypes).Where(e => e.Status == EventStatus.Published);

        if (!string.IsNullOrWhiteSpace(criteria.Category))
        {
            query = query.Where(e => EF.Functions.ILike(e.Category, $"%{criteria.Category}%"));
        }

        if (!string.IsNullOrWhiteSpace(criteria.City))
        {
            query = query.Where(e => EF.Functions.ILike(e.City, $"%{criteria.City}%"));
        }

        if (!string.IsNullOrWhiteSpace(criteria.SearchText))
        {
            query = query.Where(e => EF.Functions.ILike(e.Title, $"%{criteria.SearchText}%"));
        }

        var totalCount = await query.LongCountAsync(cancellationToken);
        var items = await query
            .OrderBy(e => e.StartsAt)
            .Skip(criteria.Skip)
            .Take(criteria.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Event>(items, criteria.Page, criteria.PageSize, totalCount);
    }

    public async Task<PagedResult<Event>> GetByOwnerAsync(Guid ownerId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.Events.Include(e => e.TicketTypes).Where(e => e.OwnerId == ownerId);

        var totalCount = await query.LongCountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(e => e.CreatedAt)
            .Skip(Math.Max(0, page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Event>(items, page, pageSize, totalCount);
    }

    public async Task AddAsync(Event @event, CancellationToken cancellationToken) =>
        await dbContext.Events.AddAsync(@event, cancellationToken);
}
