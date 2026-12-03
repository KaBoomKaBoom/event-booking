using EventBooking.BuildingBlocks.Contracts;
using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Application.Common;
using EventBooking.CatalogIdentity.Application.Events.Dtos;
using EventBooking.CatalogIdentity.Domain.Events;

namespace EventBooking.CatalogIdentity.Infrastructure.Repositories;

/// <summary>
/// Protection proxy (docs/implementation/17-design-patterns.md #3): the composition root registers this
/// as the outermost <see cref="IEventRepository"/>, so every mutation path for an organizer-owned event
/// is forced through its own ownership check rather than trusting the wrapped adapter. This is a second,
/// independent enforcement point on top of the Application-layer check already done in each command
/// handler (CLAUDE.md "Gateway authentication does not replace service-level authorization").
/// </summary>
public sealed class AuthorizingEventRepositoryProxy(IEventRepository inner) : IEventRepository
{
    public Task<Event?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        inner.GetByIdAsync(id, cancellationToken);

    public async Task<Event> GetForOwnerAsync(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        var @event = await inner.GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException("Event not found.");
        if (!@event.IsOwnedBy(ownerId))
        {
            throw new ForbiddenException("You do not own this event.");
        }

        return @event;
    }

    public Task<Event?> GetPublishedByIdAsync(Guid id, CancellationToken cancellationToken) =>
        inner.GetPublishedByIdAsync(id, cancellationToken);

    public Task<PagedResult<Event>> SearchPublishedAsync(EventSearchCriteria criteria, CancellationToken cancellationToken) =>
        inner.SearchPublishedAsync(criteria, cancellationToken);

    public Task<PagedResult<Event>> GetByOwnerAsync(Guid ownerId, int page, int pageSize, CancellationToken cancellationToken) =>
        inner.GetByOwnerAsync(ownerId, page, pageSize, cancellationToken);

    public Task AddAsync(Event @event, CancellationToken cancellationToken) =>
        inner.AddAsync(@event, cancellationToken);
}
