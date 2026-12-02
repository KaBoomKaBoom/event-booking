namespace EventBooking.CatalogIdentity.Infrastructure.Caching;

// Plain serializable shapes for the Redis cache-aside proxy. The domain Event/TicketType aggregates
// have no public setters, so they cannot be round-tripped through System.Text.Json directly; these
// DTOs are the cache wire format, converted back to domain objects via Event/TicketType.Rehydrate.

public sealed record CachedTicketType(Guid Id, string Name, decimal PriceAmount, string Currency, int Quantity, DateTimeOffset SalesStart, DateTimeOffset SalesEnd);

public sealed record CachedEvent(
    Guid Id,
    Guid OwnerId,
    string Status,
    string Title,
    string Description,
    string Venue,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Category,
    string City,
    string AdmissionMode,
    int Version,
    DateTimeOffset CreatedAt,
    string? CancelledReason,
    DateTimeOffset? CancelledAt,
    List<CachedTicketType> TicketTypes);

public sealed record CachedEventPage(List<CachedEvent> Items, int Page, int PageSize, long TotalCount);
