using System.Text.Json;
using EventBooking.BuildingBlocks.Contracts;
using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Application.Events.Dtos;
using EventBooking.CatalogIdentity.Domain.Common;
using EventBooking.CatalogIdentity.Domain.Events;
using StackExchange.Redis;

namespace EventBooking.CatalogIdentity.Infrastructure.Caching;

/// <summary>
/// Caching (virtual) proxy: Redis cache-aside around the two read paths the public catalog actually
/// hits, so a warm cache serves them without touching PostgreSQL (NFR targets: list/detail p95 under
/// load, hit ratio >=80%). Known limitation: entries are not actively invalidated on publish/cancel —
/// they simply expire after <see cref="Ttl"/>, a bounded staleness window judged acceptable for a
/// read-heavy public catalog. See docs/implementation/17-design-patterns.md #3.
/// </summary>
public sealed class CachingEventRepositoryProxy(IEventRepository inner, IConnectionMultiplexer redis) : IEventRepository
{
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(60);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public Task<Event?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => inner.GetByIdAsync(id, cancellationToken);

    public Task<Event> GetForOwnerAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
        inner.GetForOwnerAsync(id, ownerId, cancellationToken);

    public async Task<Event?> GetPublishedByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var db = redis.GetDatabase();
        var key = $"catalog:event:{id}";

        var cached = await db.StringGetAsync(key);
        if (cached.HasValue)
        {
            var dto = JsonSerializer.Deserialize<CachedEvent>((string)cached!, JsonOptions);
            return dto is null ? null : ToDomain(dto);
        }

        var @event = await inner.GetPublishedByIdAsync(id, cancellationToken);
        if (@event is not null)
        {
            await db.StringSetAsync(key, JsonSerializer.Serialize(ToDto(@event), JsonOptions), Ttl);
        }

        return @event;
    }

    public async Task<PagedResult<Event>> SearchPublishedAsync(EventSearchCriteria criteria, CancellationToken cancellationToken)
    {
        var db = redis.GetDatabase();
        var key = $"catalog:events:search:{criteria.SearchText}:{criteria.Category}:{criteria.City}:{criteria.Page}:{criteria.PageSize}".ToLowerInvariant();

        var cached = await db.StringGetAsync(key);
        if (cached.HasValue)
        {
            var dto = JsonSerializer.Deserialize<CachedEventPage>((string)cached!, JsonOptions)!;
            return new PagedResult<Event>(dto.Items.Select(ToDomain).ToList(), dto.Page, dto.PageSize, dto.TotalCount);
        }

        var page = await inner.SearchPublishedAsync(criteria, cancellationToken);
        var pageDto = new CachedEventPage(page.Items.Select(ToDto).ToList(), page.Page, page.PageSize, page.TotalCount);
        await db.StringSetAsync(key, JsonSerializer.Serialize(pageDto, JsonOptions), Ttl);

        return page;
    }

    public Task<PagedResult<Event>> GetByOwnerAsync(Guid ownerId, int page, int pageSize, CancellationToken cancellationToken) =>
        inner.GetByOwnerAsync(ownerId, page, pageSize, cancellationToken);

    public Task AddAsync(Event @event, CancellationToken cancellationToken) => inner.AddAsync(@event, cancellationToken);

    private static CachedEvent ToDto(Event @event) => new(
        @event.Id,
        @event.OwnerId,
        @event.Status.ToString(),
        @event.Title,
        @event.Description,
        @event.Venue,
        @event.StartsAt,
        @event.EndsAt,
        @event.Category,
        @event.City,
        @event.AdmissionMode.ToString(),
        @event.Version,
        @event.CreatedAt,
        @event.CancelledReason,
        @event.CancelledAt,
        @event.TicketTypes.Select(t => new CachedTicketType(t.Id, t.Name, t.Price.Amount, t.Price.Currency, t.Quantity, t.SalesStart, t.SalesEnd)).ToList());

    private static Event ToDomain(CachedEvent dto) => Event.Rehydrate(
        dto.Id,
        dto.OwnerId,
        Enum.Parse<EventStatus>(dto.Status),
        dto.Title,
        dto.Description,
        dto.Venue,
        dto.StartsAt,
        dto.EndsAt,
        dto.Category,
        dto.City,
        Enum.Parse<AdmissionMode>(dto.AdmissionMode),
        dto.Version,
        dto.CreatedAt,
        dto.CancelledReason,
        dto.CancelledAt,
        dto.TicketTypes.Select(t => TicketType.Rehydrate(t.Id, dto.Id, t.Name, new Money(t.PriceAmount, t.Currency), t.Quantity, t.SalesStart, t.SalesEnd)).ToList());
}
