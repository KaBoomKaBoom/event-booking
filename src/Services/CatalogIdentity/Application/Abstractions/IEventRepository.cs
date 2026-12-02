using EventBooking.BuildingBlocks.Contracts;
using EventBooking.CatalogIdentity.Application.Events.Dtos;
using EventBooking.CatalogIdentity.Domain.Events;

namespace EventBooking.CatalogIdentity.Application.Abstractions;

/// <summary>
/// Port behind which three decorators compose in Infrastructure: an EF Core adapter, a Redis
/// cache-aside proxy around the read paths, and a protection proxy around <see cref="GetForOwnerAsync"/>
/// (docs/implementation/17-design-patterns.md #3, CLAUDE.md "Redis cache-aside").
/// </summary>
public interface IEventRepository
{
    Task<Event?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Loads the event for mutation and throws <see cref="Application.Common.ForbiddenException"/> if <paramref name="ownerId"/> does not own it.</summary>
    Task<Event> GetForOwnerAsync(Guid id, Guid ownerId, CancellationToken cancellationToken);

    Task<Event?> GetPublishedByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<Event>> SearchPublishedAsync(EventSearchCriteria criteria, CancellationToken cancellationToken);

    Task AddAsync(Event @event, CancellationToken cancellationToken);
}
